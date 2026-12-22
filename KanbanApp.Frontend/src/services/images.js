import api from './api';

export const IMAGE_TYPES = 'image/jpeg,image/png,image/webp';

export async function uploadImage(url, file, position) {
    const formData = new FormData();
    formData.append('file', file);
    const response = await api.post(url, formData, { params: { position } });
    return response.data;
}
