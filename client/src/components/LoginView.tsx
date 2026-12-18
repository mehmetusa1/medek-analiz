import { useEffect, useState, type FormEvent } from 'react';
import { api } from '../api';
import type { User } from '../types';

interface Props {
  onSuccess: (user: User) => void;
}

export function LoginView({ onSuccess }: Props) {
  const [eposta, setEposta] = useState('');
  const [parola, setParola] = useState('');
  // Deneme hesapları yalnızca yerel kurulumda ve çevrimiçi demoda gösterilir; sunucu sürümünde asla.
  const [demoHesaplar, setDemoHesaplar] = useState(false);

  useEffect(() => {
    api
      .loginHints()
      .then((h) => {
        if (h.demoHesaplar) {
          setDemoHesaplar(true);
          setEposta('hoca@medek.edu.tr');
          setParola('Medek2026!');
        }
      })
      .catch(() => undefined);
  }, []);
  const [showPassword, setShowPassword] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const user = await api.login(eposta, parola);
      onSuccess(user);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Giriş yapılamadı.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="login-cover">
      <header style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '1rem' }}>
        <div style={{ fontWeight: 600, fontSize: '0.88rem' }}>Sınav ve Öğrenme Analizi</div>
        <div style={{ textAlign: 'right', fontSize: '0.84rem', color: 'var(--ink-muted)' }}>
          <div>2026–2027 Akademik Yılı</div>
          <div style={{ color: 'var(--ink-primary)', fontWeight: 600 }}>Akreditasyon Değerlendirme Sistemi</div>
        </div>
      </header>

      <main className="login-grid">
        <div>
          <h1 className="display-hero">
            Sınav analizi
          </h1>
          <p className="page-lead" style={{ marginTop: '2.25rem' }}>
            Öğrencilerin sınav puanlarından hangi konuları ne kadar öğrendiğini ölçün, eksik kalan alanları
            net biçimde görün ve ders için sürekli iyileştirme planı oluşturun.
          </p>
        </div>

        <section aria-labelledby="login-heading">
          <h2 id="login-heading" className="display-section" style={{ marginBottom: '1.75rem' }}>
            Oturum aç
          </h2>

          <form onSubmit={handleSubmit}>
            <div className="field">
              <label htmlFor="email">E-posta Adresi</label>
              {demoHesaplar && (
                <span id="email-hint" className="hint">
                  Örnek: hoca@medek.edu.tr
                </span>
              )}
              <input
                id="email"
                name="email"
                type="email"
                className="input"
                value={eposta}
                onChange={(e) => setEposta(e.target.value)}
                autoComplete="username"
                spellCheck={false}
                enterKeyHint="next"
                required
                aria-describedby={demoHesaplar ? 'email-hint' : undefined}
                data-error="email-error"
              />
              <div id="email-error" className="error-msg">
                <span role="img" aria-label="Hata">
                  ✕
                </span>{' '}
                Geçerli bir e-posta adresi girin.
              </div>
            </div>

            <div className="field">
              <label htmlFor="current-password">Parola</label>
              <div className="password-wrap">
                <input
                  id="current-password"
                  name="password"
                  type={showPassword ? 'text' : 'password'}
                  className="input"
                  value={parola}
                  onChange={(e) => setParola(e.target.value)}
                  autoComplete="current-password"
                  enterKeyHint="done"
                  required
                  minLength={6}
                  data-error="password-error"
                />
                <button
                  type="button"
                  className="password-toggle"
                  onClick={() => setShowPassword((v) => !v)}
                  aria-pressed={showPassword}
                >
                  {showPassword ? 'Gizle' : 'Göster'}
                </button>
              </div>
              <div id="password-error" className="error-msg">
                <span role="img" aria-label="Hata">
                  ✕
                </span>{' '}
                Parola en az 6 karakter olmalıdır.
              </div>
            </div>

            {error && (
              <div role="alert" style={{ color: 'var(--st-kritik)', fontSize: '0.86rem', marginBottom: '1rem' }}>
                {error}
              </div>
            )}

            <button type="submit" className="btn btn-primary" style={{ width: '100%', marginTop: '0.5rem' }} disabled={loading}>
              {loading ? 'Giriş yapılıyor...' : 'GİRİŞ YAP'}
            </button>
          </form>

          {demoHesaplar && (
          <div style={{ marginTop: '1.5rem', display: 'flex', gap: '1rem', flexWrap: 'wrap', fontSize: '0.8rem' }}>
            <button
              type="button"
              className="btn btn-ghost btn-sm"
              onClick={() => {
                setEposta('hoca@medek.edu.tr');
                setParola('Medek2026!');
              }}
            >
              Öğretim Elemanı Hesabı
            </button>
            <button
              type="button"
              className="btn btn-ghost btn-sm"
              onClick={() => {
                setEposta('admin@medek.edu.tr');
                setParola('Medek2026!');
              }}
            >
              Yönetici Hesabı
            </button>
          </div>
          )}
        </section>
      </main>

      <footer className="bottom-strip" style={{ paddingInline: 0 }}>
        {demoHesaplar ? (
          <>
            <span>
              <span className="muted">Öğretim Elemanı</span>
              <br />
              hoca@medek.edu.tr · Medek2026!
            </span>
            <span>
              <span className="muted">Yönetici</span>
              <br />
              admin@medek.edu.tr · Medek2026!
            </span>
            <span>
              <span className="muted">Deneme hesapları</span>
              <br />
              2026–2027
            </span>
          </>
        ) : (
          <>
            <span />
            <span>
              <span className="muted">Hesabınız yoksa</span>
              <br />
              bölüm yöneticinizle iletişime geçin
            </span>
            <span />
          </>
        )}
      </footer>
    </div>
  );
}
