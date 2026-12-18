import { useState, type FormEvent } from 'react';
import { api } from '../api';
import type { CourseSummary, DocItem, ProgramCiktisi, ProgramItem } from '../types';

interface Props {
  programs: ProgramItem[];
  courses: CourseSummary[];
  activeCourse: CourseSummary | null;
  pcs: ProgramCiktisi[];
  docs: DocItem[];
  isAdmin: boolean;
  onRefresh: (selectCourseId?: number) => Promise<void>;
  notify: (msg: string, isError?: boolean) => void;
}

export function OutcomesView({ programs, courses, activeCourse, pcs, docs, isAdmin, onRefresh, notify }: Props) {
  const [openDrawer, setOpenDrawer] = useState<'none' | 'course' | 'doc' | 'pc'>('none');

  // Yeni Ders
  const [dersKod, setDersKod] = useState('');
  const [dersAd, setDersAd] = useState('');
  const [akademikYil, setAkademikYil] = useState('2026-2027');
  const [donem, setDonem] = useState('Güz');
  const [kredi, setKredi] = useState(3);
  const [akts, setAkts] = useState(5);
  const [programId, setProgramId] = useState<number>(activeCourse?.programId ?? programs[0]?.id ?? 1);

  // Yeni Program Çıktısı
  const [pcKod, setPcKod] = useState('');
  const [pcAciklama, setPcAciklama] = useState('');

  // Yeni Ders Çıktısı
  const [docKod, setDocKod] = useState('');
  const [docAciklama, setDocAciklama] = useState('');
  const [docKonu, setDocKonu] = useState('');
  const [docHedef, setDocHedef] = useState(70);

  async function handleAddCourse(e: FormEvent) {
    e.preventDefault();
    try {
      const created = await api.createCourse({
        programId: programId || programs[0].id,
        kod: dersKod,
        ad: dersAd,
        akademikYil,
        donem,
        kredi,
        akts,
      });
      setDersKod('');
      setDersAd('');
      setOpenDrawer('none');
      await onRefresh(created.id);
      notify(`${created.kod} dersi oluşturuldu.`);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Ders eklenemedi.', true);
    }
  }

  async function handleAddPc(e: FormEvent) {
    e.preventDefault();
    if (!activeCourse) return;
    try {
      await api.createPc(activeCourse.programId, {
        kod: pcKod || `PÇ${pcs.length + 1}`,
        aciklama: pcAciklama,
        sira: pcs.length + 1,
      });
      setPcKod('');
      setPcAciklama('');
      setOpenDrawer('none');
      await onRefresh();
      notify('Program çıktısı eklendi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Program çıktısı eklenemedi.', true);
    }
  }

  async function handleDeletePc(id: number) {
    try {
      await api.deletePc(id);
      await onRefresh();
      notify('Program çıktısı silindi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Silinemedi.', true);
    }
  }

  async function handleAddDoc(e: FormEvent) {
    e.preventDefault();
    if (!activeCourse) return;
    try {
      await api.createDoc(activeCourse.id, {
        kod: docKod || `DÖÇ${docs.length + 1}`,
        aciklama: docAciklama,
        iliskiliKonu: docKonu,
        hedefKazanimYuzdesi: docHedef,
        sira: docs.length + 1,
      });
      setDocKod('');
      setDocAciklama('');
      setDocKonu('');
      setOpenDrawer('none');
      await onRefresh();
      notify('Ders öğrenme çıktısı eklendi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Öğrenme çıktısı eklenemedi.', true);
    }
  }

  async function handleDeleteDoc(id: number) {
    try {
      await api.deleteDoc(id);
      await onRefresh();
      notify('Ders öğrenme çıktısı silindi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Silinemedi.', true);
    }
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">
            Ders ve çıktılar
          </h1>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem', alignItems: 'flex-start' }}>
          <p className="page-lead">
            Derslerin sonunda öğrencilerin kazanması beklenen öğrenme çıktılarını ve programın genel mezuniyet
            hedeflerini buradan yönetin.
          </p>
          <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap' }}>
            <button
              className={`btn btn-sm ${openDrawer === 'doc' ? 'btn-primary' : ''}`}
              onClick={() => setOpenDrawer(openDrawer === 'doc' ? 'none' : 'doc')}
            >
              + Yeni Ders Çıktısı
            </button>
            {isAdmin && (
              <button
                className={`btn btn-sm ${openDrawer === 'pc' ? 'btn-primary' : ''}`}
                onClick={() => setOpenDrawer(openDrawer === 'pc' ? 'none' : 'pc')}
              >
                + Yeni Program Çıktısı
              </button>
            )}
            <button
              className={`btn btn-sm ${openDrawer === 'course' ? 'btn-primary' : ''}`}
              onClick={() => setOpenDrawer(openDrawer === 'course' ? 'none' : 'course')}
            >
              + Yeni Ders ({courses.length})
            </button>
          </div>
        </div>
      </section>

      {/* İhtiyaç Olunca Açılan Sade Ekleme Formları */}
      {openDrawer === 'doc' && (
        <form onSubmit={handleAddDoc} className="drawer-form">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            Yeni ders öğrenme çıktısı
          </h2>
          <div style={{ display: 'grid', gridTemplateColumns: '130px 1.6fr 1fr 130px', gap: '1rem' }}>
            <div className="field">
              <label htmlFor="doc-kod">Kısa Kod</label>
              <input id="doc-kod" className="input mono" placeholder={`Çıktı ${docs.length + 1}`} value={docKod} onChange={(e) => setDocKod(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="doc-acik">Öğrenme Çıktısı Açıklaması</label>
              <input id="doc-acik" className="input" placeholder="Öğrencinin ders sonunda kazanacağı beceri..." value={docAciklama} onChange={(e) => setDocAciklama(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="doc-konu">İlgili Ders Konusu</label>
              <input id="doc-konu" className="input" placeholder="Örneğin: Veritabanı sorguları" value={docKonu} onChange={(e) => setDocKonu(e.target.value)} />
            </div>
            <div className="field">
              <label htmlFor="doc-hedef">Hedef Başarı (%)</label>
              <input id="doc-hedef" type="number" className="input mono" min={10} max={100} value={docHedef} onChange={(e) => setDocHedef(Number(e.target.value))} />
            </div>
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              Kaydet
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => setOpenDrawer('none')}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      {openDrawer === 'pc' && (
        <form onSubmit={handleAddPc} className="drawer-form">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            Yeni program çıktısı
          </h2>
          <div style={{ display: 'grid', gridTemplateColumns: '140px 1fr', gap: '1rem' }}>
            <div className="field">
              <label htmlFor="pc-kod">Kısa Kod</label>
              <input id="pc-kod" className="input mono" placeholder={`Program ${pcs.length + 1}`} value={pcKod} onChange={(e) => setPcKod(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="pc-acik">Program Çıktısı Açıklaması</label>
              <input id="pc-acik" className="input" placeholder="Mezun öğrencinin sahip olması beklenen yetkinlik..." value={pcAciklama} onChange={(e) => setPcAciklama(e.target.value)} required />
            </div>
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              Kaydet
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => setOpenDrawer('none')}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      {openDrawer === 'course' && (
        <form onSubmit={handleAddCourse} className="drawer-form">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            Yeni ders oluştur
          </h2>
          <div style={{ display: 'grid', gridTemplateColumns: '140px 1.5fr 1.2fr 120px 110px 90px 90px', gap: '0.85rem' }}>
            <div className="field">
              <label htmlFor="c-kod">Ders Kodu</label>
              <input id="c-kod" className="input mono" placeholder="BLP208" value={dersKod} onChange={(e) => setDersKod(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="c-ad">Ders Adı</label>
              <input id="c-ad" className="input" placeholder="Web Programlama" value={dersAd} onChange={(e) => setDersAd(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="c-prog">Program</label>
              <select id="c-prog" className="select" value={programId} onChange={(e) => setProgramId(Number(e.target.value))}>
                {programs.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.programAdi}
                  </option>
                ))}
              </select>
            </div>
            <div className="field">
              <label htmlFor="c-yil">Akademik Yıl</label>
              <input id="c-yil" className="input mono" value={akademikYil} onChange={(e) => setAkademikYil(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="c-donem">Dönem</label>
              <select id="c-donem" className="select" value={donem} onChange={(e) => setDonem(e.target.value)}>
                <option value="Güz">Güz</option>
                <option value="Bahar">Bahar</option>
                <option value="Yaz">Yaz</option>
              </select>
            </div>
            <div className="field">
              <label htmlFor="c-kr">Kredi</label>
              <input id="c-kr" type="number" className="input mono" min={1} max={10} value={kredi} onChange={(e) => setKredi(Number(e.target.value))} />
            </div>
            <div className="field">
              <label htmlFor="c-akts">Kredi Yükü</label>
              <input id="c-akts" type="number" className="input mono" min={1} max={15} value={akts} onChange={(e) => setAkts(Number(e.target.value))} />
            </div>
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              Dersi Oluştur
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => setOpenDrawer('none')}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      {/* Ders Öğrenme Çıktıları */}
      <section className="section-block" style={{ marginTop: 0 }}>
        <div className="section-head">
          <h2 className="display-section">Ders öğrenme çıktıları ({docs.length})</h2>
          <span className="muted" style={{ fontSize: '0.86rem' }}>
            {activeCourse?.kod} — {activeCourse?.ad}
          </span>
        </div>

        <div tabIndex={0} role="region" aria-labelledby="doc-table-cap" className="table-wrapper">
          <table className="data-table stackable">
            <caption id="doc-table-cap">Aktif derse ait öğrenme çıktıları</caption>
            <thead>
              <tr>
                <th>Kod</th>
                <th>Açıklama</th>
                <th>İlgili Konu</th>
                <th>Hedef Başarı</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {docs.map((d) => (
                <tr key={d.id}>
                  <th className="mono">{d.kod}</th>
                  <td data-label="Açıklama">{d.aciklama}</td>
                  <td data-label="İlgili Konu" className="muted">
                    {d.iliskiliKonu || '—'}
                  </td>
                  <td data-label="Hedef Başarı" className="mono">
                    %{d.hedefKazanimYuzdesi}
                  </td>
                  <td style={{ textAlign: 'right' }}>
                    <button className="btn btn-danger btn-sm" onClick={() => handleDeleteDoc(d.id)}>
                      Sil
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {/* Program Çıktıları */}
      <section className="section-block">
        <div className="section-head">
          <h2 className="display-section">Program çıktıları ({pcs.length})</h2>
          <span className="muted" style={{ fontSize: '0.86rem' }}>
            {activeCourse?.programAdi}
          </span>
        </div>

        <div tabIndex={0} role="region" aria-labelledby="pc-table-cap" className="table-wrapper">
          <table className="data-table stackable">
            <caption id="pc-table-cap">Programın mezuniyet çıktıları</caption>
            <thead>
              <tr>
                <th>Kod</th>
                <th>Açıklama</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {pcs.map((pc) => (
                <tr key={pc.id}>
                  <th className="mono">{pc.kod}</th>
                  <td data-label="Açıklama">{pc.aciklama}</td>
                  <td style={{ textAlign: 'right' }}>
                    {isAdmin && (
                      <button className="btn btn-danger btn-sm" onClick={() => handleDeletePc(pc.id)}>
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
    </div>
  );
}
