import { useState } from 'react';
import { api } from '../api';
import type { CourseSummary, ExamAnalysisReport, ExamSummary, ImprovementItem } from '../types';

export type TabKey = 'dashboard' | 'outcomes' | 'matrix' | 'exams' | 'analysis' | 'puko';

interface Props {
  course: CourseSummary | null;
  exams: ExamSummary[];
  report: ExamAnalysisReport | null;
  improvements: ImprovementItem[];
  onNavigate: (tab: TabKey) => void;
  onCourseUpdated: () => Promise<void>;
  notify: (msg: string, isError?: boolean) => void;
}

export function DashboardView({ course, exams, report, improvements, onNavigate, onCourseUpdated, notify }: Props) {
  const [showThresholds, setShowThresholds] = useState(false);
  const [cokIyi, setCokIyi] = useState(course?.esikler.cokIyi ?? 85);
  const [yeterli, setYeterli] = useState(course?.esikler.yeterli ?? 70);
  const [gelistirilmeli, setGelistirilmeli] = useState(course?.esikler.gelistirilmeli ?? 50);
  const [saving, setSaving] = useState(false);

  if (!course) {
    return (
      <div>
        <h1 className="display-page">HENÜZ DERS YOK.</h1>
        <p className="page-lead" style={{ margin: '1.5rem 0' }}>
          Başlamak için ilk dersinizi ve öğrenme çıktılarını tanımlayın.
        </p>
        <button className="btn btn-primary" onClick={() => onNavigate('outcomes')}>
          Ders ve Çıktıları Tanımla
        </button>
      </div>
    );
  }

  const lowestDoc = report?.oncelikliIyilestirmeListesi[0] ?? null;
  const highestDoc =
    report?.docAnalizleri
      .filter((d) => d.olculdu && d.kazanimYuzdesi !== null)
      .sort((a, b) => (b.kazanimYuzdesi ?? 0) - (a.kazanimYuzdesi ?? 0))[0] ?? null;

  async function saveThresholds() {
    if (!course) return;
    setSaving(true);
    try {
      await api.updateThresholds(course.id, { cokIyi, yeterli, gelistirilmeli });
      await onCourseUpdated();
      setShowThresholds(false);
      notify('Başarı eşikleri güncellendi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Eşikler kaydedilemedi.', true);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">
            GENEL
            <br />
            ÖZET.
          </h1>
        </div>
        <div>
          <div style={{ fontWeight: 600, fontSize: '1.05rem', marginBottom: '0.4rem' }}>
            {course.kod} — {course.ad}
          </div>
          <p className="page-lead">
            {course.programAdi} • {course.akademikYil} {course.donem} Dönemi. Seçili sınavın soru ve öğrenme
            çıktısı sonuçlarını aşağıda özet olarak görebilirsiniz.
          </p>
        </div>
      </section>

      {/* Sade 4 Büyük Sayı (Kutusuz, Slayt Düzeni) */}
      <section className="metrics-row" aria-label="Özet Değerler">
        <div>
          <div className="metric-item-label">Genel Başarı Ortalaması</div>
          <div className="metric-item-value">
            {report?.genelBasariOrtalamasi != null ? `%${report.genelBasariOrtalamasi.toFixed(1)}` : '—'}
          </div>
          <div className="metric-item-note">{report ? `${report.sinavAd}` : 'Sınav seçilmedi'}</div>
        </div>

        <div>
          <div className="metric-item-label">En Düşük Kazanım</div>
          <div
            className="metric-item-value"
            style={{ color: lowestDoc?.hedefinAltinda ? 'var(--st-gelistir)' : 'var(--ink-display)' }}
          >
            {lowestDoc?.kazanimYuzdesi != null ? `%${lowestDoc.kazanimYuzdesi.toFixed(1)}` : '—'}
          </div>
          <div className="metric-item-note">
            {lowestDoc ? lowestDoc.iliskiliKonu || lowestDoc.aciklama : 'Henüz ölçüm yok'}
          </div>
        </div>

        <div>
          <div className="metric-item-label">En Yüksek Kazanım</div>
          <div className="metric-item-value">
            {highestDoc?.kazanimYuzdesi != null ? `%${highestDoc.kazanimYuzdesi.toFixed(1)}` : '—'}
          </div>
          <div className="metric-item-note">
            {highestDoc ? highestDoc.iliskiliKonu || highestDoc.aciklama : 'Henüz ölçüm yok'}
          </div>
        </div>

        <div>
          <div className="metric-item-label">Ders Kapsamı</div>
          <div className="metric-item-value">{course.ogrenciSayisi}</div>
          <div className="metric-item-note">
            Öğrenci • {course.docSayisi} öğrenme çıktısı • {exams.length} sınav • {improvements.length} iyileştirme
          </div>
        </div>
      </section>

      {/* Öğrenme Çıktıları Başarı Listesi */}
      <section className="section-block" style={{ marginTop: 0, borderTop: 'none' }}>
        <div className="section-head">
          <h2 className="display-section">ÖĞRENME ÇIKTILARI SIRALAMASI.</h2>
          <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
            <button className="btn btn-sm" onClick={() => setShowThresholds((v) => !v)}>
              {showThresholds ? 'Eşik Ayarını Kapat' : 'Başarı Eşiklerini Düzenle'}
            </button>
            <button className="btn btn-primary btn-sm" onClick={() => onNavigate('analysis')}>
              Grafikler ve Rapor →
            </button>
          </div>
        </div>

        {showThresholds && (
          <div className="drawer-form">
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '1.25rem', alignItems: 'end' }}>
              <div className="field" style={{ marginBottom: 0 }}>
                <label htmlFor="th-cokiyi">Çok İyi Alt Sınırı (%)</label>
                <input
                  id="th-cokiyi"
                  type="number"
                  className="input mono"
                  value={cokIyi}
                  min={1}
                  max={100}
                  onChange={(e) => setCokIyi(Number(e.target.value))}
                />
              </div>
              <div className="field" style={{ marginBottom: 0 }}>
                <label htmlFor="th-yeterli">Yeterli Alt Sınırı (%)</label>
                <input
                  id="th-yeterli"
                  type="number"
                  className="input mono"
                  value={yeterli}
                  min={1}
                  max={99}
                  onChange={(e) => setYeterli(Number(e.target.value))}
                />
              </div>
              <div className="field" style={{ marginBottom: 0 }}>
                <label htmlFor="th-gelistir">Geliştirilmeli Alt Sınırı (%)</label>
                <input
                  id="th-gelistir"
                  type="number"
                  className="input mono"
                  value={gelistirilmeli}
                  min={1}
                  max={98}
                  onChange={(e) => setGelistirilmeli(Number(e.target.value))}
                />
              </div>
              <button className="btn btn-primary btn-sm" onClick={saveThresholds} disabled={saving}>
                {saving ? 'Kaydediliyor...' : 'Eşikleri Kaydet'}
              </button>
            </div>
          </div>
        )}

        {!report || report.oncelikliIyilestirmeListesi.length === 0 ? (
          <p className="muted">Henüz puan verisi yok. Sınav ve Puanlar bölümünden notları girebilirsiniz.</p>
        ) : (
          <div tabIndex={0} role="region" aria-labelledby="dash-priority-caption" className="table-wrapper">
            <table className="data-table stackable">
              <caption id="dash-priority-caption">En düşükten en yükseğe ders öğrenme çıktıları</caption>
              <thead>
                <tr>
                  <th>Öncelik</th>
                  <th>Konu ve Öğrenme Çıktısı</th>
                  <th>Kazanım Yüzdesi</th>
                  <th>Değerlendirme</th>
                </tr>
              </thead>
              <tbody>
                {report.oncelikliIyilestirmeListesi.map((d) => (
                  <tr key={d.docId}>
                    <th className="mono">{d.oncelikSirasi}</th>
                    <td data-label="Öğrenme Çıktısı">
                      <div style={{ fontWeight: 500, color: 'var(--ink-primary)' }}>{d.iliskiliKonu || d.aciklama}</div>
                      <div className="muted" style={{ fontSize: '0.84rem' }}>
                        {d.aciklama}
                      </div>
                    </td>
                    <td data-label="Kazanım Yüzdesi" className="mono" style={{ fontWeight: 600 }}>
                      {d.kazanimYuzdesi != null ? `%${d.kazanimYuzdesi.toFixed(2)}` : 'Ölçülmedi'}
                    </td>
                    <td data-label="Değerlendirme">
                      <span className={`status-text status-${d.durumSeviyesi}`}>
                        <span className="status-dot" aria-hidden="true" />
                        {d.durumEtiketi}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
