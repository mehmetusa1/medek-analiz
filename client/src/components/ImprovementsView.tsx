import { useState, type FormEvent } from 'react';
import { api } from '../api';
import type { CourseSummary, DocItem, ExamAnalysisReport, ImprovementItem } from '../types';

interface Props {
  course: CourseSummary | null;
  docs: DocItem[];
  report: ExamAnalysisReport | null;
  improvements: ImprovementItem[];
  onRefresh: () => Promise<void>;
  notify: (msg: string, isError?: boolean) => void;
}

export function ImprovementsView({ course, docs, report, improvements, onRefresh, notify }: Props) {
  const [showForm, setShowForm] = useState(false);
  const [docId, setDocId] = useState<number>(docs[0]?.id ?? 0);
  const [konu, setKonu] = useState('');
  const [faaliyet, setFaaliyet] = useState('');
  const [sorumlu, setSorumlu] = useState(course?.ogretimElemani ?? '');
  const [hedefTarih, setHedefTarih] = useState(new Date(Date.now() + 14 * 86400000).toISOString().slice(0, 10));
  const [durum, setDurum] = useState('Planlandı');
  const [onceki, setOnceki] = useState('');
  const [sonraki, setSonraki] = useState('');
  const [izlemeNotu, setIzlemeNotu] = useState('');

  if (!course) return <p className="muted">Ders seçilmedi.</p>;

  async function handleAutoSuggest() {
    if (!report?.sinavId) return;
    try {
      await api.autoSuggestImprovements(report.sinavId);
      await onRefresh();
      notify('Düşük kazanımlı çıktılar için otomatik iyileştirme önerileri eklendi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Öneriler oluşturulamadı.', true);
    }
  }

  async function handleCreate(e: FormEvent) {
    e.preventDefault();
    if (!course) return;
    const selectedDoc = docId || docs[0]?.id;
    if (!selectedDoc) {
      notify('Önce en az bir ders öğrenme çıktısı tanımlayın.', true);
      return;
    }
    try {
      await api.createImprovement(course.id, {
        docId: selectedDoc,
        iliskiliKonu: konu,
        faaliyetAciklamasi: faaliyet,
        oneriKaynagi: 'Manuel',
        sorumluKisi: sorumlu,
        hedefTarih: hedefTarih || null,
        durum,
        oncekiKazanimYuzdesi: onceki.trim() ? Number(onceki) : null,
        sonrakiKazanimYuzdesi: sonraki.trim() ? Number(sonraki) : null,
        izlemeNotu,
      });
      setKonu('');
      setFaaliyet('');
      setOnceki('');
      setSonraki('');
      setIzlemeNotu('');
      setShowForm(false);
      await onRefresh();
      notify('İyileştirme planı kaydedildi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Kaydedilemedi.', true);
    }
  }

  async function cycleStatus(item: ImprovementItem) {
    const order = ['Planlandı', 'Uygulandı', 'İzlendi'];
    const next = order[(order.indexOf(item.durum) + 1) % order.length];
    try {
      await api.updateImprovement(item.id, {
        docId: item.docId,
        iliskiliKonu: item.iliskiliKonu,
        faaliyetAciklamasi: item.faaliyetAciklamasi,
        oneriKaynagi: item.oneriKaynagi,
        sorumluKisi: item.sorumluKisi,
        hedefTarih: item.hedefTarih,
        durum: next,
        oncekiKazanimYuzdesi: item.oncekiKazanimYuzdesi,
        sonrakiKazanimYuzdesi: item.sonrakiKazanimYuzdesi,
        izlemeNotu: item.izlemeNotu,
      });
      await onRefresh();
      notify(`Durum güncellendi: ${next}`);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Durum güncellenemedi.', true);
    }
  }

  async function handleDelete(id: number) {
    try {
      await api.deleteImprovement(id);
      await onRefresh();
      notify('Kayıt silindi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Silinemedi.', true);
    }
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">
            SÜREKLİ
            <br />
            İYİLEŞTİRME.
          </h1>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.1rem', alignItems: 'flex-start' }}>
          <p className="page-lead">
            Sınav sonuçlarında düşük kalan konular için yapılacak ek çalışmaları planlayın, uygulayın ve sonraki
            sınavda başarının ne kadar arttığını takip edin.
          </p>
          <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap' }}>
            <button className="btn btn-primary btn-sm" onClick={handleAutoSuggest} disabled={!report?.sinavId}>
              Otomatik Öneri Oluştur
            </button>
            <button className="btn btn-sm" onClick={() => setShowForm((v) => !v)}>
              {showForm ? 'Formu Kapat' : '+ Yeni İyileştirme Ekle'}
            </button>
          </div>
        </div>
      </section>

      {/* 4 Adımlı İyileştirme Döngüsü — Kısaltmasız, Sade */}
      <section className="cycle-row" aria-label="İyileştirme Adımları">
        <div>
          <div className="cycle-title">1. Planla</div>
          <div className="muted" style={{ fontSize: '0.84rem' }}>
            Ders çıktılarını ve hedef başarı oranını belirle.
          </div>
        </div>
        <div>
          <div className="cycle-title">2. Uygula</div>
          <div className="muted" style={{ fontSize: '0.84rem' }}>
            Sınavları yap ve öğrenci puanlarını kaydet.
          </div>
        </div>
        <div>
          <div className="cycle-title">3. Kontrol Et</div>
          <div className="muted" style={{ fontSize: '0.84rem' }}>
            Hangi konularda eksik öğrenme olduğunu gör.
          </div>
        </div>
        <div>
          <div className="cycle-title">4. Önlem Al</div>
          <div className="muted" style={{ fontSize: '0.84rem' }}>
            Ek çalışma yap ve sonraki sınavda etkisini ölç.
          </div>
        </div>
      </section>

      {showForm && (
        <form onSubmit={handleCreate} className="drawer-form" style={{ marginTop: '2rem' }}>
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            YENİ İYİLEŞTİRME PLANI.
          </h2>
          <div className="split-2">
            <div>
              <div className="field">
                <label htmlFor="imp-doc">İlgili Öğrenme Çıktısı</label>
                <select
                  id="imp-doc"
                  className="select"
                  value={docId || docs[0]?.id || ''}
                  onChange={(e) => setDocId(Number(e.target.value))}
                  required
                >
                  {docs.map((d) => (
                    <option key={d.id} value={d.id}>
                      {d.kod} — {d.iliskiliKonu || d.aciklama}
                    </option>
                  ))}
                </select>
              </div>
              <div className="field">
                <label htmlFor="imp-konu">Konu Başlığı</label>
                <input id="imp-konu" className="input" placeholder="Örneğin: Veritabanı bağlantısı" value={konu} onChange={(e) => setKonu(e.target.value)} required />
              </div>
              <div className="field">
                <label htmlFor="imp-faal">Yapılacak İyileştirme Çalışması</label>
                <textarea
                  id="imp-faal"
                  className="textarea"
                  rows={2}
                  placeholder="Ek laboratuvar dersi, örnek kod çözümü..."
                  value={faaliyet}
                  onChange={(e) => setFaaliyet(e.target.value)}
                  required
                />
              </div>
            </div>

            <div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1rem' }}>
                <div className="field">
                  <label htmlFor="imp-sor">Sorumlu Öğretim Elemanı</label>
                  <input id="imp-sor" className="input" value={sorumlu} onChange={(e) => setSorumlu(e.target.value)} />
                </div>
                <div className="field">
                  <label htmlFor="imp-tar">Hedef Tarih</label>
                  <input id="imp-tar" type="date" className="input mono" value={hedefTarih} onChange={(e) => setHedefTarih(e.target.value)} />
                </div>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: '1rem' }}>
                <div className="field">
                  <label htmlFor="imp-durum">Durum</label>
                  <select id="imp-durum" className="select" value={durum} onChange={(e) => setDurum(e.target.value)}>
                    <option value="Planlandı">Planlandı</option>
                    <option value="Uygulandı">Uygulandı</option>
                    <option value="İzlendi">İzlendi</option>
                  </select>
                </div>
                <div className="field">
                  <label htmlFor="imp-onc">Önceki Başarı (%)</label>
                  <input id="imp-onc" type="number" step="0.1" className="input mono" value={onceki} onChange={(e) => setOnceki(e.target.value)} placeholder="55" />
                </div>
                <div className="field">
                  <label htmlFor="imp-son">Sonraki Başarı (%)</label>
                  <input id="imp-son" type="number" step="0.1" className="input mono" value={sonraki} onChange={(e) => setSonraki(e.target.value)} placeholder="78" />
                </div>
              </div>
              <div className="field">
                <label htmlFor="imp-not">Sonuç ve Gözlem Notu</label>
                <input id="imp-not" className="input" value={izlemeNotu} onChange={(e) => setIzlemeNotu(e.target.value)} placeholder="Sonraki sınavdaki değişim notu..." />
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', gap: '0.75rem', marginTop: '0.5rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              Planı Kaydet
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => setShowForm(false)}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      {/* Kayıtlı İyileştirme Faaliyetleri */}
      <section className="section-block" style={{ marginTop: 0, borderTop: 'none' }}>
        <div className="section-head">
          <h2 className="display-section">PLANLANAN VE TAMAMLANAN ÇALIŞMALAR ({improvements.length}).</h2>
          <span className="muted" style={{ fontSize: '0.84rem' }}>
            Durumu değiştirmek için üzerine tıklayın.
          </span>
        </div>

        {improvements.length === 0 ? (
          <p className="muted">Henüz iyileştirme kaydı yok. Yukarıdan otomatik öneri oluşturabilir veya yeni plan ekleyebilirsiniz.</p>
        ) : (
          <div tabIndex={0} role="region" aria-labelledby="puko-table-cap" className="table-wrapper">
            <table className="data-table stackable">
              <caption id="puko-table-cap">Sürekli iyileştirme çalışma kayıtları</caption>
              <thead>
                <tr>
                  <th>Konu</th>
                  <th>Yapılacak Çalışma</th>
                  <th>Sorumlu ve Tarih</th>
                  <th>Başarı Değişimi</th>
                  <th>Durum</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {improvements.map((item) => {
                  const delta =
                    item.oncekiKazanimYuzdesi != null && item.sonrakiKazanimYuzdesi != null
                      ? item.sonrakiKazanimYuzdesi - item.oncekiKazanimYuzdesi
                      : null;
                  return (
                    <tr key={item.id}>
                      <th>
                        <div>{item.iliskiliKonu}</div>
                        <div className="mono muted" style={{ fontSize: '0.76rem', fontWeight: 400 }}>
                          {item.docKod}
                        </div>
                      </th>
                      <td data-label="Çalışma">
                        <div>{item.faaliyetAciklamasi}</div>
                        {item.izlemeNotu && (
                          <div className="muted" style={{ fontSize: '0.82rem', marginTop: '0.2rem' }}>
                            {item.izlemeNotu}
                          </div>
                        )}
                      </td>
                      <td data-label="Sorumlu ve Tarih">
                        <div>{item.sorumluKisi || '—'}</div>
                        <div className="mono muted" style={{ fontSize: '0.78rem' }}>
                          {item.hedefTarih ? new Date(item.hedefTarih).toLocaleDateString('tr-TR') : '—'}
                        </div>
                      </td>
                      <td data-label="Başarı Değişimi" className="mono">
                        {item.oncekiKazanimYuzdesi != null ? `%${item.oncekiKazanimYuzdesi.toFixed(1)}` : '—'} →{' '}
                        {item.sonrakiKazanimYuzdesi != null ? `%${item.sonrakiKazanimYuzdesi.toFixed(1)}` : '—'}
                        {delta != null && (
                          <div style={{ fontSize: '0.78rem', color: delta >= 0 ? 'var(--ink-display)' : 'var(--st-kritik)' }}>
                            {delta >= 0 ? '+' : ''}
                            {delta.toFixed(1)} puan
                          </div>
                        )}
                      </td>
                      <td data-label="Durum">
                        <button
                          type="button"
                          className="btn btn-sm"
                          onClick={() => cycleStatus(item)}
                          title="Durumu sıradaki aşamaya geçir"
                        >
                          {item.durum}
                        </button>
                      </td>
                      <td style={{ textAlign: 'right' }}>
                        <button className="btn btn-danger btn-sm" onClick={() => handleDelete(item.id)}>
                          Sil
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
