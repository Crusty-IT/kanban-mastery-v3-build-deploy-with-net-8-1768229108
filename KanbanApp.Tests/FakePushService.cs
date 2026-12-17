using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;

namespace KanbanApp.Tests;

public record SentPush(string Endpoint, string Body, string Url);

public class FakePushService : HttpMessageHandler
{
    private readonly Channel<SentPush> _sent = Channel.CreateUnbounded<SentPush>();
    private readonly ECDiffieHellman _deviceKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
    private readonly byte[] _authSecret = RandomNumberGenerator.GetBytes(16);

    public ConcurrentDictionary<string, Func<HttpResponseMessage>> Failures { get; } = new();

    public object SubscriptionKeys => new
    {
        p256dh = Base64Url.EncodeToString(PublicKey),
        auth = Base64Url.EncodeToString(_authSecret)
    };

    private byte[] PublicKey
    {
        get
        {
            var point = _deviceKey.ExportParameters(false).Q;
            return [4, .. point.X!, .. point.Y!];
        }
    }

    public async Task<SentPush> NextAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        return await _sent.Reader.ReadAsync(timeout.Token);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization!.Scheme.Should().Be("vapid");
        request.Content!.Headers.ContentEncoding.Should().Equal("aes128gcm");

        var endpoint = request.RequestUri!.AbsoluteUri;
        var payload = Decrypt(await request.Content.ReadAsByteArrayAsync(cancellationToken));
        _sent.Writer.TryWrite(new SentPush(
            endpoint,
            payload.GetProperty("body").GetString()!,
            payload.GetProperty("url").GetString()!));

        return Failures.TryGetValue(endpoint, out var failure)
            ? failure()
            : new HttpResponseMessage(HttpStatusCode.Created);
    }

    private JsonElement Decrypt(byte[] message)
    {
        const int saltLength = 16;
        const int senderKeyOffset = 21;
        const int senderKeyLength = 65;
        const int tagLength = 16;

        var salt = message[..saltLength];
        var senderKey = message[senderKeyOffset..(senderKeyOffset + senderKeyLength)];
        var encrypted = message[(senderKeyOffset + senderKeyLength)..];

        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = senderKey[1..33], Y = senderKey[33..] }
        });
        var sharedSecret = _deviceKey.DeriveRawSecretAgreement(sender.PublicKey);
        var keyInfo = (byte[])[.. "WebPush: info\0"u8, .. PublicKey, .. senderKey];
        var inputKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, 32, _authSecret, keyInfo);
        var contentKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, inputKey, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, inputKey, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        var plaintext = new byte[encrypted.Length - tagLength];
        using var aes = new AesGcm(contentKey, tagLength);
        aes.Decrypt(nonce, encrypted[..^tagLength], encrypted[^tagLength..], plaintext);

        var json = Encoding.UTF8.GetString(plaintext.AsSpan(0, plaintext.AsSpan().LastIndexOf((byte)2)));
        return JsonDocument.Parse(json).RootElement;
    }
}
