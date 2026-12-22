import { COLORS } from '../utils/colors';

export default function ColorPicker({ value, onChange, size = '28px' }) {
    return (
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', marginTop: '4px' }}>
            {COLORS.map(color => {
                const selected = value === color;
                return (
                    <button
                        key={color}
                        type="button"
                        onClick={() => onChange(color)}
                        aria-label={`Select color ${color}`}
                        aria-pressed={selected}
                        style={{
                            width: size, height: size, borderRadius: '50%', background: color,
                            border: selected ? '3px solid #fff' : '2px solid transparent',
                            outline: selected ? `2px solid ${color}` : 'none',
                            padding: 0, cursor: 'pointer'
                        }}
                    />
                );
            })}
        </div>
    );
}
