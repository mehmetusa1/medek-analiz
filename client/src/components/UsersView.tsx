import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { api } from '../api';
import type { CourseSummary, UserListItem } from '../types';

interface Props {
  currentUserId: number;
  courses: CourseSummary[];
  onCoursesChanged: () => Promise<void>;
  notify: (msg: string, isError?: boolean) => void;
}

const MIN_LEN = 10;
const rolAdi = (r: string) => (r === 'Yonetici' ? 'Yönetici' : 'Öğretim elemanı');

export function UsersView({ currentUserId, courses, onCoursesChanged, notify }: Props) {
  const [users, setUsers] = useState<UserListItem[]>([]);
  const [open, setOpen] = useState(false);
  const [adSoyad, setAdSoyad] = useState('');
  const [eposta, setEposta] = useState('');
  const [rol, setRol] = useState('OgretimElemani');
  const [parola, setParola] = useState('');
  const [resetId, setResetId] = useState<number | null>(null);
  const [resetPw, setResetPw] = useState('');

  const fail = useCallback(
    (err: unknown, fallback: string) => notify(err instanceof Error ? err.message : fallback, true),
    [notify]
  );

  const load = useCallback(async () => {
    try {
      setUsers(await api.getUsers());
    } catch (err) {
      fail(err, 'Kullanıcılar yüklenemedi.');
    }
  }, [fail]);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    try {
      await api.createUser({ adSoyad, eposta, rol, parola });
      setAdSoyad('');
      setEposta('');
      setParola('');
      setRol('OgretimElemani');
      setOpen(false);
      notify('Kullanıcı eklendi. Geçici parolayı ona güvenli bir yolla iletin; girişte "Hesabım"dan değiştirebilir.');
      await load();
    } catch (err) {
      fail(err, 'Kullanıcı eklenemedi.');
    }
  }

  async function handleReset(e: FormEvent) {
    e.preventDefault();
    if (resetId === null) return;
    try {
      await api.resetUserPassword(resetId, resetPw);
      setResetId(null);
      setResetPw('');
      notify('Parola sıfırlandı; kullanıcının açık oturumları kapandı.');
    } catch (err) {
      fail(err, 'Parola sıfırlanamadı.');
    }
  }

  async function handleDelete(u: UserListItem) {
    const ek = u.dersSayisi > 0 ? ` ${u.dersSayisi} dersi "Atanmadı" olarak kalır (ders verisi silinmez).` : '';
    if (!window.confirm(`${u.adSoyad} silinsin mi?${ek}`)) return;
    try {
      await api.deleteUser(u.id);
      notify('Kullanıcı silindi.');
      await Promise.all([load(), onCoursesChanged()]);
    } catch (err) {
      fail(err, 'Kullanıcı silinemedi.');
    }
  }

  async function handleAssign(courseId: number, value: string) {
    try {
      await api.assignInstructor(courseId, value === '' ? null : Number(value));
      notify('Ders ataması güncellendi.');
      await Promise.all([load(), onCoursesChanged()]);
    } catch (err) {
      fail(err, 'Atama yapılamadı.');
    }
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">Kullanıcılar</h1>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem', alignItems: 'flex-start' }}>
          <p className="page-lead">
            Öğretim elemanı ekleyin, parolasını sıfırlayın ve derslerini atayın. Bir öğretim elemanı yalnızca
            kendisine atanmış dersi görür.
          </p>
          <button className={`btn btn-sm ${open ? 'btn-primary' : ''}`} onClick={() => setOpen((v) => !v)}>
            Yeni kullanıcı
          </button>
        </div>
      </section>

      {open && (
        <form onSubmit={handleCreate} className="drawer-form">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            Yeni kullanıcı
          </h2>
          <div style={{ display: 'grid', gridTemplateColumns: '1.2fr 1.2fr 1fr 1.2fr', gap: '1rem' }}>
            <div className="field">
              <label htmlFor="u-ad">Ad soyad</label>
              <input id="u-ad" className="input" value={adSoyad} onChange={(e) => setAdSoyad(e.target.value)} required maxLength={120} />
            </div>
            <div className="field">
              <label htmlFor="u-mail">E-posta</label>
              <input id="u-mail" type="email" className="input" value={eposta} onChange={(e) => setEposta(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="u-rol">Rol</label>
              <select id="u-rol" className="select" value={rol} onChange={(e) => setRol(e.target.value)}>
                <option value="OgretimElemani">Öğretim elemanı</option>
                <option value="Yonetici">Yönetici</option>
              </select>
            </div>
            <div className="field">
              <label htmlFor="u-pw">Geçici parola</label>
              <span className="hint">En az {MIN_LEN} karakter.</span>
              <input id="u-pw" type="text" autoComplete="off" className="input mono" minLength={MIN_LEN} value={parola} onChange={(e) => setParola(e.target.value)} required />
            </div>
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              Ekle
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => setOpen(false)}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      {resetId !== null && (
        <form onSubmit={handleReset} className="drawer-form">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            Parola sıfırla: {users.find((u) => u.id === resetId)?.adSoyad}
          </h2>
          <div className="field" style={{ maxWidth: '24rem' }}>
            <label htmlFor="r-pw">Yeni geçici parola</label>
            <span className="hint">En az {MIN_LEN} karakter.</span>
            <input id="r-pw" type="text" autoComplete="off" className="input mono" minLength={MIN_LEN} value={resetPw} onChange={(e) => setResetPw(e.target.value)} required />
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              Sıfırla
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => { setResetId(null); setResetPw(''); }}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      <section className="section-block" style={{ marginTop: 0 }}>
        <div className="section-head">
          <h2 className="display-section">Kullanıcılar ({users.length})</h2>
        </div>
        <div tabIndex={0} role="region" aria-labelledby="user-table-cap" className="table-wrapper">
          <table className="data-table stackable">
            <caption id="user-table-cap">Sistemdeki kullanıcılar</caption>
            <thead>
              <tr>
                <th>Ad soyad</th>
                <th>E-posta</th>
                <th>Rol</th>
                <th>Ders</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => (
                <tr key={u.id}>
                  <th>{u.adSoyad}</th>
                  <td data-label="E-posta" className="mono">{u.eposta}</td>
                  <td data-label="Rol">{rolAdi(u.rol)}</td>
                  <td data-label="Ders" className="mono">{u.dersSayisi}</td>
                  <td style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>
                    <button className="btn btn-sm" onClick={() => { setResetId(u.id); setResetPw(''); }}>
                      Parola sıfırla
                    </button>{' '}
                    {u.id !== currentUserId && (
                      <button className="btn btn-danger btn-sm" onClick={() => handleDelete(u)}>
                        Sil
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="section-block">
        <div className="section-head">
          <h2 className="display-section">Ders atamaları</h2>
        </div>
        <div tabIndex={0} role="region" aria-labelledby="assign-table-cap" className="table-wrapper">
          <table className="data-table stackable">
            <caption id="assign-table-cap">Her dersin öğretim elemanı</caption>
            <thead>
              <tr>
                <th>Ders</th>
                <th>Öğretim elemanı</th>
              </tr>
            </thead>
            <tbody>
              {courses.map((c) => {
                return (
                  <tr key={c.id}>
                    <th>
                      <span className="mono">{c.kod}</span> {c.ad}
                    </th>
                    <td data-label="Öğretim elemanı">
                      <select
                        aria-label={`${c.kod} öğretim elemanı`}
                        className="select"
                        value={c.ogretimElemaniId ?? ''}
                        onChange={(e) => handleAssign(c.id, e.target.value)}
                      >
                        <option value="">Atanmadı</option>
                        {users.map((u) => (
                          <option key={u.id} value={u.id}>
                            {u.adSoyad}
                          </option>
                        ))}
                      </select>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
