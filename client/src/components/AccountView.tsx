import { useState, type FormEvent } from 'react';
import { api } from '../api';
import type { User } from '../types';

interface Props {
  user: User;
  notify: (msg: string, isError?: boolean) => void;
}

const MIN_LEN = 10;

export function AccountView({ user, notify }: Props) {
  const [mevcut, setMevcut] = useState('');
  const [yeni, setYeni] = useState('');
  const [tekrar, setTekrar] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (yeni.length < MIN_LEN) return setError(`Yeni parola en az ${MIN_LEN} karakter olmalıdır.`);
    if (yeni !== tekrar) return setError('Yeni parola ile tekrarı aynı değil.');
    setBusy(true);
    try {
      await api.changePassword(mevcut, yeni);
      setMevcut('');
      setYeni('');
      setTekrar('');
      notify('Parolanız değiştirildi. Diğer cihazlardaki oturumlar kapatıldı.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Parola değiştirilemedi.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">Hesabım</h1>
        </div>
        <p className="page-lead">
          {user.adSoyad} · {user.eposta} · {user.rol === 'Yonetici' ? 'Yönetici' : 'Öğretim elemanı'}
        </p>
      </section>

      <section className="section-block" style={{ marginTop: 0 }}>
        <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
          Parolayı değiştir
        </h2>
        <form onSubmit={handleSubmit} className="drawer-form" style={{ maxWidth: '28rem' }}>
          <div className="field">
            <label htmlFor="acc-mevcut">Mevcut parola</label>
            <input id="acc-mevcut" type="password" autoComplete="current-password" className="input" value={mevcut} onChange={(e) => setMevcut(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="acc-yeni">Yeni parola</label>
            <span className="hint">En az {MIN_LEN} karakter.</span>
            <input id="acc-yeni" type="password" autoComplete="new-password" className="input" minLength={MIN_LEN} value={yeni} onChange={(e) => setYeni(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="acc-tekrar">Yeni parola (tekrar)</label>
            <input id="acc-tekrar" type="password" autoComplete="new-password" className="input" value={tekrar} onChange={(e) => setTekrar(e.target.value)} required />
          </div>
          {error && (
            <p role="alert" style={{ color: 'var(--danger, #b3261e)', margin: '0 0 1rem' }}>
              {error}
            </p>
          )}
          <button type="submit" className="btn btn-primary btn-sm" disabled={busy}>
            {busy ? 'Kaydediliyor…' : 'Parolayı değiştir'}
          </button>
        </form>
      </section>
    </div>
  );
}
