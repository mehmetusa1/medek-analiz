import { useEffect, useState } from 'react';
import { api } from '../api';
import type { CourseSummary, MatrixResponse } from '../types';

interface Props {
  course: CourseSummary | null;
  onMatrixSaved: () => Promise<void>;
  notify: (msg: string, isError?: boolean) => void;
}

const WEIGHT_LABELS: Record<number, string> = {
  0: 'İlişki Yok',
  1: 'Düşük Katkı',
  2: 'Orta Katkı',
  3: 'Yüksek Katkı',
};

export function MatrixView({ course, onMatrixSaved, notify }: Props) {
  const [matrix, setMatrix] = useState<MatrixResponse | null>(null);
  const [weights, setWeights] = useState<Record<string, number>>({});
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!course) return;
    api.getMatrix(course.id).then((res) => {
      setMatrix(res);
      const map: Record<string, number> = {};
      for (const h of res.hucreler) {
        map[`${h.docId}-${h.pcId}`] = h.iliskiAgirligi;
      }
      setWeights(map);
    });
  }, [course]);

  if (!course || !matrix) {
    return <p className="muted">İlişki tablosu yükleniyor...</p>;
  }

  function cycleWeight(docId: number, pcId: number) {
    const key = `${docId}-${pcId}`;
    const next = ((weights[key] ?? 0) + 1) % 4;
    setWeights((prev) => ({ ...prev, [key]: next }));
  }

  async function handleSave() {
    if (!course || !matrix) return;
    setSaving(true);
    try {
      const hucreler = [];
      for (const d of matrix.docler) {
        for (const p of matrix.pcler) {
          hucreler.push({
            docId: d.id,
            pcId: p.id,
            iliskiAgirligi: weights[`${d.id}-${p.id}`] ?? 0,
          });
        }
      }
      await api.saveMatrix(course.id, hucreler);
      await onMatrixSaved();
      notify('Çıktı ilişkileri kaydedildi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Kaydedilemedi.', true);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">
            ÇIKTI
            <br />
            İLİŞKİLERİ.
          </h1>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.1rem', alignItems: 'flex-start' }}>
          <p className="page-lead">
            Her ders öğrenme çıktısının program çıktılarına ne kadar katkı verdiğini kutulara tıklayarak belirleyin.
          </p>
          <button className="btn btn-primary btn-sm" onClick={handleSave} disabled={saving}>
            {saving ? 'Kaydediliyor...' : 'Değişiklikleri Kaydet'}
          </button>
        </div>
      </section>

      <div style={{ display: 'flex', gap: '1.5rem', flexWrap: 'wrap', padding: '1rem 0', borderTop: '1px solid var(--line)', borderBottom: '1px solid var(--line)', marginBottom: '2rem', fontSize: '0.84rem' }}>
        {[0, 1, 2, 3].map((w) => (
          <span key={w} style={{ display: 'inline-flex', alignItems: 'center', gap: '0.5rem' }}>
            <span
              className={`matrix-w-${w}`}
              style={{
                display: 'inline-grid',
                placeItems: 'center',
                width: 24,
                height: 24,
                border: '1px solid var(--line-strong)',
                fontFamily: 'var(--font-mono)',
                fontWeight: 700,
              }}
            >
              {w}
            </span>
            <span className="muted">{WEIGHT_LABELS[w]}</span>
          </span>
        ))}
      </div>

      <div tabIndex={0} role="region" aria-labelledby="matrix-table-cap" className="table-wrapper">
        <table className="data-table">
          <caption id="matrix-table-cap">Ders çıktıları ile program çıktıları arasındaki katkı düzeyi</caption>
          <thead>
            <tr>
              <th>Ders Öğrenme Çıktısı</th>
              {matrix.pcler.map((pc) => (
                <th key={pc.id} title={pc.aciklama} style={{ textAlign: 'center', paddingRight: '0.5rem' }}>
                  {pc.kod}
                </th>
              ))}
              <th style={{ textAlign: 'center' }}>Toplam Katkı</th>
            </tr>
          </thead>
          <tbody>
            {matrix.docler.map((doc) => {
              const rowSum = matrix.pcler.reduce((acc, p) => acc + (weights[`${doc.id}-${p.id}`] ?? 0), 0);
              return (
                <tr key={doc.id}>
                  <th style={{ minWidth: '280px' }}>
                    <div style={{ fontWeight: 600 }}>{doc.iliskiliKonu || doc.kod}</div>
                    <div className="muted" style={{ fontWeight: 300, fontSize: '0.82rem' }}>
                      {doc.aciklama}
                    </div>
                  </th>
                  {matrix.pcler.map((pc) => {
                    const val = weights[`${doc.id}-${pc.id}`] ?? 0;
                    return (
                      <td key={pc.id} style={{ textAlign: 'center', paddingRight: '0.5rem' }}>
                        <button
                          type="button"
                          className={`matrix-cell-btn matrix-w-${val}`}
                          onClick={() => cycleWeight(doc.id, pc.id)}
                          aria-label={`${doc.kod} ile ${pc.kod} katkısı: ${WEIGHT_LABELS[val]}`}
                          title={`${doc.kod} → ${pc.kod}: ${WEIGHT_LABELS[val]}`}
                        >
                          {val}
                        </button>
                      </td>
                    );
                  })}
                  <td className="mono" style={{ textAlign: 'center', fontWeight: 600 }}>
                    {rowSum}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
