import {
  BarElement,
  CategoryScale,
  Chart as ChartJS,
  Legend,
  LinearScale,
  LineElement,
  PointElement,
  Title,
  Tooltip,
  type ChartOptions,
} from 'chart.js';
import { Bar, Line } from 'react-chartjs-2';
import { api } from '../api';
import type { CourseComparison, ExamAnalysisReport } from '../types';

ChartJS.register(CategoryScale, LinearScale, BarElement, PointElement, LineElement, Title, Tooltip, Legend);

interface Props {
  report: ExamAnalysisReport | null;
  comparison: CourseComparison | null;
  notify: (msg: string, isError?: boolean) => void;
}

const baseGridColor = 'rgba(255,255,255,0.08)';
const tickColor = '#8c8c8c';

const commonBarOptions: ChartOptions<'bar'> = {
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: { labels: { color: '#d5d5d5', font: { family: 'Poppins', size: 12 } } },
  },
  scales: {
    x: { ticks: { color: tickColor, font: { family: 'Poppins', size: 11 } }, grid: { display: false } },
    y: {
      min: 0,
      max: 100,
      ticks: { color: tickColor, font: { family: 'Poppins', size: 11 }, callback: (v) => `%${v}` },
      grid: { color: baseGridColor },
    },
  },
};

function colorForLevel(level: string): string {
  switch (level) {
    case 'cok_iyi':
      return '#d5d5d5';
    case 'yeterli':
      return '#b4b4b4';
    case 'gelistirilmeli':
      return '#7a7a7a';
    case 'kritik':
      return '#e0705f';
    default:
      return '#333333';
  }
}

export function AnalysisView({ report, comparison, notify }: Props) {
  if (!report) {
    return <p className="muted">Sonuçları görmek için önce bir sınav seçin.</p>;
  }

  async function handleSnapshot() {
    if (!report?.sinavId) return;
    try {
      await api.saveSnapshot(report.sinavId);
      notify('Bu analiz sonucu arşive kaydedildi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Kaydedilemedi.', true);
    }
  }

  const questionChartData = {
    labels: report.soruAnalizleri.map((q) => `Soru ${q.soruNo}`),
    datasets: [
      {
        label: 'Soru Başarı Yüzdesi',
        data: report.soruAnalizleri.map((q) => q.basariYuzdesi ?? 0),
        backgroundColor: '#d5d5d5',
      },
    ],
  };

  const sortedDocs = [...report.docAnalizleri].sort(
    (a, b) => (a.kazanimYuzdesi ?? -1) - (b.kazanimYuzdesi ?? -1)
  );
  const docChartData = {
    labels: sortedDocs.map((d) => d.iliskiliKonu || d.kod),
    datasets: [
      {
        label: 'Kazanım Yüzdesi',
        data: sortedDocs.map((d) => d.kazanimYuzdesi ?? 0),
        backgroundColor: sortedDocs.map((d) => colorForLevel(d.durumSeviyesi)),
      },
    ],
  };
  const horizontalOptions: ChartOptions<'bar'> = {
    ...commonBarOptions,
    indexAxis: 'y',
    scales: {
      x: {
        min: 0,
        max: 100,
        ticks: { color: tickColor, font: { family: 'Poppins', size: 11 }, callback: (v) => `%${v}` },
        grid: { color: baseGridColor },
      },
      y: { ticks: { color: '#d5d5d5', font: { family: 'Poppins', size: 11 } }, grid: { display: false } },
    },
  };

  const pcChartData = {
    labels: report.pcAnalizleri.map((p) => p.kod),
    datasets: [
      {
        label: 'Program Çıktısı Katkısı (%)',
        data: report.pcAnalizleri.map((p) => p.katkiYuzdesi ?? 0),
        backgroundColor: report.pcAnalizleri.map((p) => colorForLevel(p.durumSeviyesi)),
      },
    ],
  };

  const palette = ['#5c5c5c', '#d5d5d5', '#8c8c8c', '#b4b4b4'];
  const comparisonBarData = comparison
    ? {
        labels: comparison.docKodlari,
        datasets: comparison.sinavlar.map((ex, i) => ({
          label: `${ex.sinavTuru}`,
          data: comparison.docKodlari.map((k) => ex.docKazanimi[k] ?? 0),
          backgroundColor: palette[i % palette.length],
        })),
      }
    : null;

  const trendLineData = comparison
    ? {
        labels: comparison.sinavlar.map((s) => `${s.sinavTuru} (${new Date(s.tarih).toLocaleDateString('tr-TR')})`),
        datasets: [
          {
            label: 'Genel Başarı Ortalaması (%)',
            data: comparison.sinavlar.map((s) => s.genelOrtalama ?? 0),
            borderColor: '#d5d5d5',
            backgroundColor: '#d5d5d5',
            borderWidth: 2,
            pointRadius: 5,
            tension: 0.2,
          },
        ],
      }
    : null;

  const lineOptions: ChartOptions<'line'> = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { labels: { color: '#d5d5d5', font: { family: 'Poppins', size: 12 } } },
    },
    scales: {
      x: { ticks: { color: tickColor, font: { family: 'Poppins', size: 11 } }, grid: { display: false } },
      y: {
        min: 0,
        max: 100,
        ticks: { color: tickColor, font: { family: 'Poppins', size: 11 }, callback: (v) => `%${v}` },
        grid: { color: baseGridColor },
      },
    },
  };

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">
            SONUÇLAR
            <br />
            VE RAPOR.
          </h1>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.1rem', alignItems: 'flex-start' }}>
          <p className="page-lead">
            <strong style={{ color: 'var(--ink-primary)' }}>{report.sinavAd}</strong> — {report.degerlendirilenOgrenciSayisi}/
            {report.toplamOgrenciSayisi} öğrenci değerlendirildi, genel başarı ortalaması{' '}
            <strong className="mono" style={{ color: 'var(--ink-primary)' }}>
              {report.genelBasariOrtalamasi != null ? `%${report.genelBasariOrtalamasi.toFixed(2)}` : 'ölçülmedi'}
            </strong>
            .
          </p>
          {report.sinavId && (
            <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap' }}>
              <a className="btn btn-primary btn-sm" href={`/api/exams/${report.sinavId}/export/pdf`}>
                PDF Raporu İndir
              </a>
              <a className="btn btn-sm" href={`/api/exams/${report.sinavId}/export/excel`}>
                Excel Raporu İndir
              </a>
              <button className="btn btn-ghost btn-sm" onClick={handleSnapshot}>
                Arşive Kaydet
              </button>
            </div>
          )}
        </div>
      </section>

      {/* Grafikler — Kutusuz Ferah İki Sütun */}
      <section className="section-block" style={{ marginTop: 0 }}>
        <div className="split-2">
          <div>
            <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
              SORU BAZLI BAŞARI.
            </h2>
            <div className="chart-box">
              <Bar data={questionChartData} options={commonBarOptions} />
            </div>
          </div>

          <div>
            <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
              ÖĞRENME ÇIKTILARI BAŞARISI.
            </h2>
            <div className="chart-box">
              <Bar data={docChartData} options={horizontalOptions} />
            </div>
          </div>
        </div>
      </section>

      <section className="section-block">
        <div className="split-2">
          <div>
            <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
              PROGRAM ÇIKTILARINA KATKI.
            </h2>
            <div className="chart-box">
              <Bar data={pcChartData} options={commonBarOptions} />
            </div>
          </div>

          <div>
            <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
              VİZE VE FİNAL KARŞILAŞTIRMASI.
            </h2>
            <div className="chart-box">
              {comparisonBarData && comparison && comparison.sinavlar.length > 0 ? (
                <Bar data={comparisonBarData} options={commonBarOptions} />
              ) : (
                <p className="muted">Karşılaştırma için birden fazla sınav verisi gerekir.</p>
              )}
            </div>
          </div>
        </div>
      </section>

      {trendLineData && comparison && comparison.sinavlar.length >= 2 && (
        <section className="section-block">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            SINAVLAR ARASI GELİŞİM.
          </h2>
          <div className="chart-box" style={{ height: '240px' }}>
            <Line data={trendLineData} options={lineOptions} />
          </div>
        </section>
      )}

      {/* Ayrıntılı Tablolar */}
      <section className="section-block">
        <div className="split-2">
          <div>
            <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
              SORU DETAYLARI.
            </h2>
            <div tabIndex={0} role="region" aria-labelledby="an-q-cap" className="table-wrapper">
              <table className="data-table stackable">
                <caption id="an-q-cap">Soru bazlı ortalama ve başarı sıralaması</caption>
                <thead>
                  <tr>
                    <th>Soru</th>
                    <th>Tam Puan</th>
                    <th>Ortalama</th>
                    <th>Başarı</th>
                    <th>Sıra</th>
                  </tr>
                </thead>
                <tbody>
                  {report.soruAnalizleri.map((q) => (
                    <tr key={q.soruId}>
                      <th>Soru {q.soruNo}</th>
                      <td data-label="Tam Puan" className="mono">
                        {q.maksimumPuan}
                      </td>
                      <td data-label="Ortalama" className="mono">
                        {q.ortalamaPuan != null ? q.ortalamaPuan.toFixed(2) : '—'}
                      </td>
                      <td data-label="Başarı" className="mono" style={{ fontWeight: 600 }}>
                        {q.basariYuzdesi != null ? `%${q.basariYuzdesi.toFixed(2)}` : 'Ölçülmedi'}
                      </td>
                      <td data-label="Sıra" className="mono muted">
                        {q.basariSirasi != null ? `${q.basariSirasi}.` : '—'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div>
            <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
              PROGRAM ÇIKTISI SONUÇLARI.
            </h2>
            <div tabIndex={0} role="region" aria-labelledby="an-pc-cap" className="table-wrapper">
              <table className="data-table stackable">
                <caption id="an-pc-cap">Dersin program çıktılarına katkı yüzdeleri</caption>
                <thead>
                  <tr>
                    <th>Çıktı</th>
                    <th>Toplam Ağırlık</th>
                    <th>Katkı Yüzdesi</th>
                    <th>Değerlendirme</th>
                  </tr>
                </thead>
                <tbody>
                  {report.pcAnalizleri.map((p) => (
                    <tr key={p.pcId}>
                      <th className="mono" title={p.aciklama}>
                        {p.kod}
                      </th>
                      <td data-label="Toplam Ağırlık" className="mono">
                        {p.toplamIliskiAgirligi}
                      </td>
                      <td data-label="Katkı Yüzdesi" className="mono" style={{ fontWeight: 600 }}>
                        {p.katkiYuzdesi != null ? `%${p.katkiYuzdesi.toFixed(2)}` : 'Ölçülmedi'}
                      </td>
                      <td data-label="Değerlendirme">
                        <span className={`status-text status-${p.durumSeviyesi}`}>
                          <span className="status-dot" aria-hidden="true" />
                          {p.durumEtiketi}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </section>

      <section className="section-block">
        <aside className="note-line">
          <strong style={{ color: 'var(--ink-display)' }}>Değerlendirme Notu: </strong>
          {report.hesaplamaModeliNotu}
        </aside>
      </section>
    </div>
  );
}
