import { useEffect, useRef, useState, type FormEvent } from 'react';
import { api, downloadUrl } from '../api';
import type { CourseSummary, DocItem, ExamScoreGrid, ExamSummary } from '../types';
import { questionLabel } from '../utils/questionLabel';

interface Props {
  course: CourseSummary | null;
  docs: DocItem[];
  exams: ExamSummary[];
  activeExamId: number | null;
  onSelectExam: (examId: number) => void;
  onDataChanged: (selectExamId?: number) => Promise<void>;
  notify: (msg: string, isError?: boolean) => void;
}

interface DraftQuestion {
  soruNo: number;
  baslik: string;
  maksimumPuan: number;
  katkilar: { docId: number; katkiYuzdesi: number }[];
}

export function ExamsScoresView({ course, docs, exams, activeExamId, onSelectExam, onDataChanged, notify }: Props) {
  const [grid, setGrid] = useState<ExamScoreGrid | null>(null);
  const [cellValues, setCellValues] = useState<Record<string, string>>({});
  const [savingScores, setSavingScores] = useState(false);

  const [showAddStudent, setShowAddStudent] = useState(false);
  const [ogrNo, setOgrNo] = useState('');
  const [ogrAd, setOgrAd] = useState('');

  const [showNewExam, setShowNewExam] = useState(false);
  const [examAd, setExamAd] = useState('Bütünleme Sınavı');
  const [examTur, setExamTur] = useState('Bütünleme');
  const [examTarih, setExamTarih] = useState(new Date().toISOString().slice(0, 10));
  const [draftQuestions, setDraftQuestions] = useState<DraftQuestion[]>([]);
  const [editingExamId, setEditingExamId] = useState<number | null>(null);
  const [quickCount, setQuickCount] = useState(10);
  const [quickPoints, setQuickPoints] = useState(10);
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  useEffect(() => {
    if (!activeExamId) {
      setGrid(null);
      return;
    }
    api.getScores(activeExamId).then((res) => {
      setGrid(res);
      const map: Record<string, string> = {};
      for (const p of res.puanlar) {
        map[`${p.ogrenciId}-${p.soruId}`] = p.alinanPuan === null ? '' : String(p.alinanPuan);
      }
      setCellValues(map);
    });
  }, [activeExamId]);


  if (!course) return <p className="muted">Ders seçilmedi.</p>;

  async function handleSaveScores() {
    if (!grid || !activeExamId) return;
    const payload: { ogrenciId: number; soruId: number; alinanPuan: number | null }[] = [];

    for (const st of grid.ogrenciler) {
      for (const q of grid.sorular) {
        const raw = (cellValues[`${st.id}-${q.id}`] ?? '').trim();
        if (raw === '') {
          payload.push({ ogrenciId: st.id, soruId: q.id, alinanPuan: null });
        } else {
          const num = Number(raw.replace(',', '.'));
          if (Number.isNaN(num) || num < 0 || num > q.maksimumPuan) {
            notify(`${st.adSoyad} — Soru ${q.soruNo} puanı 0 ile ${q.maksimumPuan} arasında olmalıdır.`, true);
            return;
          }
          payload.push({ ogrenciId: st.id, soruId: q.id, alinanPuan: num });
        }
      }
    }

    setSavingScores(true);
    try {
      await api.saveScores(activeExamId, payload);
      await onDataChanged();
      notify('Puanlar kaydedildi ve sonuçlar güncellendi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Puanlar kaydedilemedi.', true);
    } finally {
      setSavingScores(false);
    }
  }

  async function handleAddStudent(e: FormEvent) {
    e.preventDefault();
    if (!course) return;
    try {
      await api.createStudent(course.id, { ogrenciNo: ogrNo, adSoyad: ogrAd });
      setOgrNo('');
      setOgrAd('');
      setShowAddStudent(false);
      if (activeExamId) {
        const res = await api.getScores(activeExamId);
        setGrid(res);
      }
      await onDataChanged();
      notify('Yeni öğrenci eklendi.');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Öğrenci eklenemedi.', true);
    }
  }

  async function handleExcelUpload(file: File | undefined) {
    if (!file || !activeExamId) return;
    try {
      const res = await api.importScoresExcel(activeExamId, file);
      const updated = await api.getScores(activeExamId);
      setGrid(updated);
      const map: Record<string, string> = {};
      for (const p of updated.puanlar) {
        map[`${p.ogrenciId}-${p.soruId}`] = p.alinanPuan === null ? '' : String(p.alinanPuan);
      }
      setCellValues(map);
      await onDataChanged();
      const warnText = res.uyarilar.length > 0 ? ` (${res.uyarilar.length} uyarı: ${res.uyarilar[0]})` : '';
      notify(`Excel aktarıldı: ${res.islenenHucre} puan kaydedildi, ${res.eklenenOgrenci} yeni öğrenci eklendi.${warnText}`);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Excel dosyası okunamadı.', true);
    } finally {
      if (fileInputRef.current) fileInputRef.current.value = '';
    }
  }

  function blankQuestion(soruNo: number, maksimumPuan = 10): DraftQuestion {
    return {
      soruNo,
      baslik: '',
      maksimumPuan,
      katkilar: docs.length > 0 ? [{ docId: docs[0].id, katkiYuzdesi: 100 }] : [],
    };
  }

  function openNewExam() {
    setEditingExamId(null);
    setExamAd('Yeni sınav');
    setExamTur('Vize');
    setExamTarih(new Date().toISOString().slice(0, 10));
    setDraftQuestions([blankQuestion(1)]);
    setShowNewExam(true);
  }

  async function openEditExam() {
    if (!activeExamId) return;
    try {
      const ex = await api.getExam(activeExamId);
      setEditingExamId(ex.id);
      setExamAd(ex.ad);
      setExamTur(ex.tur);
      setExamTarih(String(ex.tarih).slice(0, 10));
      setDraftQuestions(
        ex.sorular.map((q) => ({
          soruNo: q.soruNo,
          baslik: q.baslik === `Soru ${q.soruNo}` ? '' : q.baslik,
          maksimumPuan: q.maksimumPuan,
          katkilar: q.katkilar.map((k) => ({ docId: k.docId, katkiYuzdesi: k.katkiYuzdesi })),
        }))
      );
      setShowNewExam(true);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Sınav açılamadı.', true);
    }
  }

  function closeExamForm() {
    setShowNewExam(false);
    setEditingExamId(null);
    setDraftQuestions([]);
  }

  function addQuestion() {
    setDraftQuestions((prev) => [...prev, blankQuestion(Math.max(0, ...prev.map((q) => q.soruNo)) + 1)]);
  }

  /** Hızlı ekle: aynı tam puanlı N soru ekler (ör. 20 test sorusu x 5 puan). */
  function addQuickQuestions() {
    const n = Math.floor(quickCount);
    if (!(n >= 1 && n <= 100) || !(quickPoints > 0)) {
      notify('Soru sayısı 1-100 arasında, puan 0\'dan büyük olmalıdır.', true);
      return;
    }
    setDraftQuestions((prev) => {
      const start = Math.max(0, ...prev.map((q) => q.soruNo));
      return [...prev, ...Array.from({ length: n }, (_, i) => blankQuestion(start + i + 1, quickPoints))];
    });
  }

  function removeQuestion(idx: number) {
    setDraftQuestions((prev) => {
      const next = prev.filter((_, i) => i !== idx);
      // Yeni sınavda numaralar yeniden dizilir; düzenlemede numara değişmez (puanlar numaraya bağlıdır).
      return editingExamId === null ? next.map((q, i) => ({ ...q, soruNo: i + 1 })) : next;
    });
  }

  async function handleCreateExam(e: FormEvent) {
    e.preventDefault();
    if (!course) return;
    if (draftQuestions.length === 0) {
      notify('Sınavda en az bir soru olmalıdır.', true);
      return;
    }
    for (const q of draftQuestions) {
      const sum = q.katkilar.reduce((acc, k) => acc + Number(k.katkiYuzdesi || 0), 0);
      if (Math.abs(sum - 100) > 0.01) {
        notify(`Soru ${q.soruNo} için katkı yüzdeleri toplamı %100 olmalıdır (mevcut: %${sum}).`, true);
        return;
      }
    }
    const body = {
      ad: examAd,
      tur: examTur,
      tarih: examTarih,
      akademikYil: course.akademikYil,
      donem: course.donem,
      sorular: draftQuestions.map((q) => ({ ...q, baslik: q.baslik.trim() || `Soru ${q.soruNo}` })),
    };
    try {
      if (editingExamId !== null) {
        const silinecek = (grid?.sorular ?? []).filter((q) => !draftQuestions.some((d) => d.soruNo === q.soruNo));
        if (
          silinecek.length > 0 &&
          !window.confirm(
            `${silinecek.map((q) => q.soruNo).join(', ')} numaralı soru(lar) silinecek ve bu sorulara girilmiş puanlar da silinecek. Devam edilsin mi?`
          )
        )
          return;
        const updated = await api.updateExam(editingExamId, body);
        closeExamForm();
        await onDataChanged(updated.id);
        notify(`${updated.ad} güncellendi.`);
      } else {
        const created = await api.createExam(course.id, body);
        closeExamForm();
        await onDataChanged(created.id);
        notify(`${created.ad} oluşturuldu. Şimdi öğrencileri ekleyip puanları girebilirsiniz.`);
      }
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Sınav kaydedilemedi.', true);
    }
  }

  function updateDraftQuestion(idx: number, patch: Partial<DraftQuestion>) {
    setDraftQuestions((prev) => prev.map((q, i) => (i === idx ? { ...q, ...patch } : q)));
  }

  function addDocLinkToQuestion(qIdx: number) {
    if (docs.length === 0) return;
    setDraftQuestions((prev) =>
      prev.map((q, i) => {
        if (i !== qIdx) return q;
        const usedIds = new Set(q.katkilar.map((k) => k.docId));
        const nextDoc = docs.find((d) => !usedIds.has(d.id)) ?? docs[0];
        return { ...q, katkilar: [...q.katkilar, { docId: nextDoc.id, katkiYuzdesi: 0 }] };
      })
    );
  }

  return (
    <div>
      <section className="slide-header">
        <div>
          <h1 className="display-page">
            Sınav ve puanlar
          </h1>
        </div>
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem', alignItems: 'flex-start' }}>
          <p className="page-lead">
            Sınav sorularını öğrenme çıktılarıyla eşleştirin ve öğrenci puanlarını tabloya ya da Excel dosyasından
            girin.
          </p>
          <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap' }}>
            {exams.map((ex) => (
              <button
                key={ex.id}
                className={`btn btn-sm ${ex.id === activeExamId ? 'btn-primary' : ''}`}
                onClick={() => onSelectExam(ex.id)}
              >
                {ex.ad}
              </button>
            ))}
            <button className="btn btn-sm" onClick={() => (showNewExam && editingExamId === null ? closeExamForm() : openNewExam())}>
              {showNewExam && editingExamId === null ? 'Vazgeç' : '+ Yeni Sınav'}
            </button>
            {activeExamId && (
              <button className="btn btn-sm" onClick={() => (showNewExam && editingExamId !== null ? closeExamForm() : openEditExam())}>
                {showNewExam && editingExamId !== null ? 'Vazgeç' : 'Soruları düzenle'}
              </button>
            )}
          </div>
        </div>
      </section>

      {showNewExam && (
        <form onSubmit={handleCreateExam} className="drawer-form">
          <h2 className="display-section" style={{ marginBottom: '1.25rem' }}>
            {editingExamId === null ? 'Yeni sınav oluştur' : 'Sınavı ve soruları düzenle'}
          </h2>
          <div style={{ display: 'grid', gridTemplateColumns: '2fr 1fr 1fr', gap: '1rem', marginBottom: '1.5rem' }}>
            <div className="field">
              <label htmlFor="ex-ad">Sınav Adı</label>
              <input id="ex-ad" className="input" value={examAd} onChange={(e) => setExamAd(e.target.value)} required />
            </div>
            <div className="field">
              <label htmlFor="ex-tur">Sınav Türü</label>
              <select id="ex-tur" className="select" value={examTur} onChange={(e) => setExamTur(e.target.value)}>
                <option value="Vize">Vize</option>
                <option value="Final">Final</option>
                <option value="Bütünleme">Bütünleme</option>
                <option value="Proje">Proje</option>
                <option value="Quiz">Kısa Sınav</option>
              </select>
            </div>
            <div className="field">
              <label htmlFor="ex-tarih">Tarih</label>
              <input id="ex-tarih" type="date" className="input mono" value={examTarih} onChange={(e) => setExamTarih(e.target.value)} required />
            </div>
          </div>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
            <span className="muted" style={{ fontSize: '0.88rem' }}>
              Her sorunun konusunu yazın, tam puanını ve bağlı olduğu öğrenme çıktısını seçin. Çıktı katkı toplamı
              her soru için %100 olmalıdır.
            </span>
            <button type="button" className="btn btn-sm" onClick={addQuestion}>
              + Soru ekle
            </button>
          </div>
          <div style={{ display: 'flex', gap: '0.6rem', alignItems: 'center', flexWrap: 'wrap', marginBottom: '1rem' }}>
            <span className="muted" style={{ fontSize: '0.86rem' }}>Hızlı ekle:</span>
            <input aria-label="Eklenecek soru sayısı" type="number" className="input mono" style={{ width: '5rem' }} min={1} max={100} value={quickCount} onChange={(e) => setQuickCount(Number(e.target.value))} />
            <span className="muted" style={{ fontSize: '0.86rem' }}>soru, her biri</span>
            <input aria-label="Her sorunun tam puanı" type="number" className="input mono" style={{ width: '5rem' }} min={1} max={100} step="0.5" value={quickPoints} onChange={(e) => setQuickPoints(Number(e.target.value))} />
            <span className="muted" style={{ fontSize: '0.86rem' }}>puan</span>
            <button type="button" className="btn btn-sm" onClick={addQuickQuestions}>
              Ekle
            </button>
          </div>
          {draftQuestions.length === 0 && (
            <p className="muted">Henüz soru yok. "Soru ekle" ya da "Hızlı ekle" ile başlayın.</p>
          )}

          {draftQuestions.map((q, qIdx) => {
            const totalPct = q.katkilar.reduce((acc, k) => acc + Number(k.katkiYuzdesi || 0), 0);
            const validPct = Math.abs(totalPct - 100) <= 0.01;
            return (
              <div key={qIdx} style={{ padding: '1rem 0', borderBottom: '1px solid var(--line)' }}>
                <div style={{ display: 'grid', gridTemplateColumns: '80px 2fr 120px 130px', gap: '1rem', alignItems: 'center', marginBottom: '0.75rem' }}>
                  <span style={{ fontWeight: 600 }}>Soru {q.soruNo}</span>
                  <input
                    className="input"
                    aria-label={`Soru ${q.soruNo} konusu`}
                    maxLength={200}
                    value={q.baslik}
                    onChange={(e) => updateDraftQuestion(qIdx, { baslik: e.target.value })}
                    placeholder="Konu, ör. SQL JOIN sorgusu"
                  />
                  <input
                    type="number"
                    className="input mono"
                    aria-label={`Soru ${q.soruNo} tam puanı`}
                    min={0.5}
                    max={100}
                    step="0.5"
                    value={q.maksimumPuan}
                    onChange={(e) => updateDraftQuestion(qIdx, { maksimumPuan: Number(e.target.value) })}
                  />
                  <span style={{ fontSize: '0.82rem', color: validPct ? 'var(--ink-display)' : 'var(--st-kritik)' }}>
                    Toplam: %{totalPct}
                  </span>
                </div>
                <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', alignItems: 'center' }}>
                  {q.katkilar.map((k, kIdx) => (
                    <div key={kIdx} style={{ display: 'inline-flex', gap: '0.4rem', alignItems: 'center' }}>
                      <select
                        className="select"
                        style={{ width: 'auto', fontSize: '0.84rem' }}
                        value={k.docId}
                        onChange={(e) => {
                          const updated = q.katkilar.map((item, idx) =>
                            idx === kIdx ? { ...item, docId: Number(e.target.value) } : item
                          );
                          updateDraftQuestion(qIdx, { katkilar: updated });
                        }}
                      >
                        {docs.map((d) => (
                          <option key={d.id} value={d.id}>
                            {d.iliskiliKonu || d.kod}
                          </option>
                        ))}
                      </select>
                      <input
                        type="number"
                        className="input mono"
                        style={{ width: '64px', fontSize: '0.84rem', textAlign: 'center' }}
                        min={1}
                        max={100}
                        value={k.katkiYuzdesi}
                        onChange={(e) => {
                          const updated = q.katkilar.map((item, idx) =>
                            idx === kIdx ? { ...item, katkiYuzdesi: Number(e.target.value) } : item
                          );
                          updateDraftQuestion(qIdx, { katkilar: updated });
                        }}
                      />
                      <span className="muted">%</span>
                    </div>
                  ))}
                  <button type="button" className="btn btn-ghost btn-sm" onClick={() => addDocLinkToQuestion(qIdx)}>
                    + Başka çıktı ekle
                  </button>
                  <button type="button" className="btn btn-danger btn-sm" onClick={() => removeQuestion(qIdx)}>
                    Soruyu kaldır
                  </button>
                </div>
              </div>
            );
          })}

          <div style={{ marginTop: '1.25rem', display: 'flex', gap: '0.75rem' }}>
            <button type="submit" className="btn btn-primary btn-sm">
              {editingExamId === null ? 'Sınavı kaydet' : 'Değişiklikleri kaydet'} (toplam {draftQuestions.reduce((a, b) => a + b.maksimumPuan, 0)} puan)
            </button>
            <button type="button" className="btn btn-ghost btn-sm" onClick={closeExamForm}>
              Vazgeç
            </button>
          </div>
        </form>
      )}

      {grid && (
        <section className="section-block" style={{ marginTop: 0 }}>
          <div className="section-head">
            <div>
              <h2 className="display-section">{grid.sinavAd}</h2>
              <p className="muted" style={{ fontSize: '0.84rem', margin: '0.35rem 0 0' }}>
                Boş bırakılan kutular puan girilmedi olarak sayılır; 0 yazılırsa öğrenci değerlendirilmiş sayılır.
              </p>
            </div>
            <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
              <a className="btn btn-sm" href={downloadUrl('template', grid.sinavId)}>
                Excel Şablonu İndir
              </a>
              <button type="button" className="btn btn-sm" onClick={() => fileInputRef.current?.click()}>
                Excel'den Yükle
              </button>
              <input
                ref={fileInputRef}
                type="file"
                accept=".xlsx"
                className="visually-hidden"
                onChange={(e) => handleExcelUpload(e.target.files?.[0])}
              />
              <button className="btn btn-sm" onClick={() => setShowAddStudent((v) => !v)}>
                + Öğrenci Ekle
              </button>
              <button className="btn btn-primary btn-sm" onClick={handleSaveScores} disabled={savingScores}>
                {savingScores ? 'Kaydediliyor...' : 'Puanları Kaydet'}
              </button>
            </div>
          </div>

          {showAddStudent && (
            <form onSubmit={handleAddStudent} className="drawer-form">
              <div style={{ display: 'grid', gridTemplateColumns: '180px 1fr auto auto', gap: '1rem', alignItems: 'end' }}>
                <div className="field" style={{ marginBottom: 0 }}>
                  <label htmlFor="st-no">Öğrenci Numarası</label>
                  <input id="st-no" className="input mono" placeholder="20261006" value={ogrNo} onChange={(e) => setOgrNo(e.target.value)} required />
                </div>
                <div className="field" style={{ marginBottom: 0 }}>
                  <label htmlFor="st-ad">Ad Soyad</label>
                  <input id="st-ad" className="input" placeholder="Öğrenci adı soyadı" value={ogrAd} onChange={(e) => setOgrAd(e.target.value)} required />
                </div>
                <button type="submit" className="btn btn-primary btn-sm">
                  Ekle
                </button>
                <button type="button" className="btn btn-ghost btn-sm" onClick={() => setShowAddStudent(false)}>
                  Vazgeç
                </button>
              </div>
            </form>
          )}

          <div tabIndex={0} role="region" aria-labelledby="score-grid-cap" className="table-wrapper">
            <table className="data-table">
              <caption id="score-grid-cap">Öğrencilerin soru bazlı sınav puanları</caption>
              <thead>
                <tr>
                  <th>Öğrenci</th>
                  {grid.sorular.map((q) => (
                    <th key={q.id} style={{ textAlign: 'center', paddingRight: '0.5rem' }}>
                      <div style={{ color: 'var(--ink-display)', fontWeight: 600 }}>
                        {questionLabel(q.soruNo, q.baslik)} ({q.maksimumPuan}p)
                      </div>
                      <div className="muted" style={{ fontSize: '0.72rem', fontWeight: 300 }}>
                        {q.katkilar
                          .map((k) => {
                            const d = docs.find((x) => x.id === k.docId);
                            return `${d?.kod ?? 'Çıktı'} %${k.katkiYuzdesi}`;
                          })
                          .join(' + ')}
                      </div>
                    </th>
                  ))}
                  <th style={{ textAlign: 'center' }}>Toplam Puan</th>
                </tr>
              </thead>
              <tbody>
                {grid.ogrenciler.map((st) => {
                  let studentSum = 0;
                  let hasAny = false;
                  for (const q of grid.sorular) {
                    const raw = (cellValues[`${st.id}-${q.id}`] ?? '').trim();
                    if (raw !== '' && !Number.isNaN(Number(raw))) {
                      studentSum += Number(raw);
                      hasAny = true;
                    }
                  }
                  return (
                    <tr key={st.id}>
                      <th style={{ minWidth: '220px' }}>
                        <div>{st.adSoyad}</div>
                        <div className="mono muted" style={{ fontSize: '0.76rem', fontWeight: 400 }}>
                          {st.ogrenciNo}
                        </div>
                      </th>
                      {grid.sorular.map((q) => {
                        const key = `${st.id}-${q.id}`;
                        const val = cellValues[key] ?? '';
                        const trimmed = val.trim();
                        const num = Number(trimmed);
                        const isErr = trimmed !== '' && (Number.isNaN(num) || num < 0 || num > q.maksimumPuan);
                        const isEmpty = trimmed === '';
                        const isZero = !isEmpty && !isErr && num === 0;
                        return (
                          <td key={q.id} style={{ textAlign: 'center', paddingRight: '0.5rem' }}>
                            <input
                              type="number"
                              step="0.5"
                              min={0}
                              max={q.maksimumPuan}
                              placeholder="—"
                              aria-label={`${st.adSoyad} Soru ${q.soruNo} puanı (en fazla ${q.maksimumPuan})`}
                              className={`score-input ${isErr ? 'is-error' : isEmpty ? 'is-empty' : isZero ? 'is-zero' : ''}`}
                              value={val}
                              data-q={q.id}
                              onChange={(e) => setCellValues((prev) => ({ ...prev, [key]: e.target.value }))}
                              onKeyDown={(e) => {
                                if (e.key !== 'Enter') return;
                                e.preventDefault();
                                const col = Array.from(
                                  document.querySelectorAll<HTMLInputElement>(`input.score-input[data-q="${q.id}"]`)
                                );
                                col[col.indexOf(e.currentTarget) + 1]?.focus();
                              }}
                            />
                          </td>
                        );
                      })}
                      <td className="mono" style={{ textAlign: 'center', fontWeight: 600 }}>
                        {hasAny ? studentSum.toFixed(1) : '—'}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  );
}
