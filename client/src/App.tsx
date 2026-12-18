import { useCallback, useEffect, useState } from 'react';
import { api, DEMO } from './api';
import { AnalysisView } from './components/AnalysisView';
import { DashboardView, type TabKey } from './components/DashboardView';
import { ExamsScoresView } from './components/ExamsScoresView';
import { ImprovementsView } from './components/ImprovementsView';
import { AccountView } from './components/AccountView';
import { UsersView } from './components/UsersView';
import { LoginView } from './components/LoginView';
import { MatrixView } from './components/MatrixView';
import { OutcomesView } from './components/OutcomesView';
import type {
  CourseComparison,
  CourseSummary,
  DocItem,
  ExamAnalysisReport,
  ExamSummary,
  ImprovementItem,
  ProgramCiktisi,
  ProgramItem,
  User,
} from './types';
import { initAriaInvalidSync } from './utils/ariaSync';

const NAV_ITEMS: { key: TabKey; label: string }[] = [
  { key: 'dashboard', label: 'Özet' },
  { key: 'outcomes', label: 'Ders ve çıktılar' },
  { key: 'matrix', label: 'Çıktı ilişkileri' },
  { key: 'exams', label: 'Sınav ve puanlar' },
  { key: 'analysis', label: 'Sonuçlar ve rapor' },
  { key: 'puko', label: 'İyileştirme' },
];

// Hesap ve kullanıcı yönetimi sunucu ister; sunucusuz çevrimiçi demoda gösterilmez.
function navItemsFor(user: User) {
  if (DEMO) return NAV_ITEMS;
  return [
    ...NAV_ITEMS,
    ...(user.rol === 'Yonetici' ? [{ key: 'users' as TabKey, label: 'Kullanıcılar' }] : []),
    { key: 'account' as TabKey, label: 'Hesabım' },
  ];
}

export default function App() {
  const [user, setUser] = useState<User | null>(null);
  const [authChecked, setAuthChecked] = useState(false);
  const [tab, setTab] = useState<TabKey>('dashboard');

  const [programs, setPrograms] = useState<ProgramItem[]>([]);
  const [courses, setCourses] = useState<CourseSummary[]>([]);
  const [activeCourseId, setActiveCourseId] = useState<number | null>(null);
  const [pcs, setPcs] = useState<ProgramCiktisi[]>([]);
  const [docs, setDocs] = useState<DocItem[]>([]);
  const [exams, setExams] = useState<ExamSummary[]>([]);
  const [activeExamId, setActiveExamId] = useState<number | null>(null);
  const [report, setReport] = useState<ExamAnalysisReport | null>(null);
  const [comparison, setComparison] = useState<CourseComparison | null>(null);
  const [improvements, setImprovements] = useState<ImprovementItem[]>([]);

  const [toast, setToast] = useState<{ msg: string; isError: boolean } | null>(null);

  const notify = useCallback((msg: string, isError = false) => {
    setToast({ msg, isError });
  }, []);

  useEffect(() => {
    if (!toast) return;
    const t = window.setTimeout(() => setToast(null), 4000);
    return () => window.clearTimeout(t);
  }, [toast]);

  useEffect(() => initAriaInvalidSync(), []);

  useEffect(() => {
    api
      .me()
      .then((u) => setUser(u))
      .catch(() => setUser(null))
      .finally(() => setAuthChecked(true));
  }, []);

  const loadBaseData = useCallback(async (preferredCourseId?: number) => {
    const [progs, crs] = await Promise.all([api.getPrograms(), api.getCourses()]);
    setPrograms(progs);
    setCourses(crs);
    setActiveCourseId((prev) => {
      if (preferredCourseId && crs.some((c) => c.id === preferredCourseId)) return preferredCourseId;
      if (prev && crs.some((c) => c.id === prev)) return prev;
      return crs[0]?.id ?? null;
    });
  }, []);

  const activeCourse = courses.find((c) => c.id === activeCourseId) ?? null;

  const loadCourseData = useCallback(async (course: CourseSummary | null, preferredExamId?: number) => {
    if (!course) {
      setPcs([]);
      setDocs([]);
      setExams([]);
      setActiveExamId(null);
      setReport(null);
      setComparison(null);
      setImprovements([]);
      return;
    }

    const [pcList, docList, examList, comp, imps] = await Promise.all([
      api.getPcs(course.programId),
      api.getDocs(course.id),
      api.getExams(course.id),
      api.getCourseComparison(course.id),
      api.getImprovements(course.id),
    ]);

    setPcs(pcList);
    setDocs(docList);
    setExams(examList);
    setComparison(comp);
    setImprovements(imps);

    setActiveExamId((prev) => {
      if (preferredExamId && examList.some((e) => e.id === preferredExamId)) return preferredExamId;
      if (prev && examList.some((e) => e.id === prev)) return prev;
      return examList[0]?.id ?? null;
    });
  }, []);

  useEffect(() => {
    if (user) {
      loadBaseData().catch((err) => notify(err instanceof Error ? err.message : 'Veriler yüklenemedi.', true));
    }
  }, [user, loadBaseData, notify]);

  useEffect(() => {
    if (user && activeCourse) {
      loadCourseData(activeCourse).catch((err) =>
        notify(err instanceof Error ? err.message : 'Ders verileri yüklenemedi.', true)
      );
    }
  }, [user, activeCourse, loadCourseData, notify]);

  useEffect(() => {
    if (!user || !activeExamId) {
      setReport(null);
      return;
    }
    api
      .getExamAnalysis(activeExamId)
      .then((rep) => setReport(rep))
      .catch(() => setReport(null));
  }, [user, activeExamId]);

  async function refreshAll(selectCourseId?: number, selectExamId?: number) {
    await loadBaseData(selectCourseId);
    const targetCourse = courses.find((c) => c.id === (selectCourseId ?? activeCourseId)) ?? activeCourse;
    if (targetCourse) {
      await loadCourseData(targetCourse, selectExamId);
      const targetExamId = selectExamId ?? activeExamId;
      if (targetExamId) {
        try {
          const rep = await api.getExamAnalysis(targetExamId);
          setReport(rep);
        } catch {
          setReport(null);
        }
      }
    }
  }

  async function handleLogout() {
    await api.logout();
    setUser(null);
  }

  if (!authChecked) {
    return (
      <div className="login-cover" style={{ justifyContent: 'center', alignItems: 'center' }}>
        <div className="display-section">Yükleniyor...</div>
      </div>
    );
  }

  if (!user) {
    return <LoginView onSuccess={(u) => setUser(u)} />;
  }

  return (
    <div className="editorial-shell">
      <header className="top-strip">
        <div className="top-strip-brand">Sınav ve Öğrenme Analizi</div>

        <div className="top-strip-controls">
          {courses.length > 0 && (
            <select
              aria-label="Aktif Ders"
              className="select select-top"
              value={activeCourseId ?? ''}
              onChange={(e) => {
                setActiveCourseId(Number(e.target.value));
                setActiveExamId(null);
              }}
            >
              {courses.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.kod} — {c.ad}
                </option>
              ))}
            </select>
          )}

          {exams.length > 0 && (
            <select
              aria-label="Aktif Sınav"
              className="select select-top"
              value={activeExamId ?? ''}
              onChange={(e) => setActiveExamId(Number(e.target.value))}
            >
              {exams.map((ex) => (
                <option key={ex.id} value={ex.id}>
                  {ex.ad}
                </option>
              ))}
            </select>
          )}

          <button className="btn btn-ghost btn-sm" onClick={handleLogout}>
            Çıkış Yap
          </button>
        </div>
      </header>

      <nav className="toc-nav" aria-label="Bölümler">
        {navItemsFor(user).map((item) => (
          <button
            key={item.key}
            className={`toc-nav-btn ${tab === item.key ? 'active' : ''}`}
            aria-current={tab === item.key ? 'page' : undefined}
            onClick={() => setTab(item.key)}
          >
            {item.label}
          </button>
        ))}
      </nav>

      <main className="main-stage">
        {tab === 'dashboard' && (
          <DashboardView
            course={activeCourse}
            exams={exams}
            report={report}
            improvements={improvements}
            onNavigate={setTab}
            onCourseUpdated={() => refreshAll()}
            notify={notify}
          />
        )}

        {tab === 'outcomes' && (
          <OutcomesView
            programs={programs}
            courses={courses}
            activeCourse={activeCourse}
            pcs={pcs}
            docs={docs}
            isAdmin={user.rol === 'Yonetici'}
            onRefresh={(cid) => refreshAll(cid)}
            notify={notify}
          />
        )}

        {tab === 'matrix' && (
          <MatrixView course={activeCourse} onMatrixSaved={() => refreshAll()} notify={notify} />
        )}

        {tab === 'exams' && (
          <ExamsScoresView
            course={activeCourse}
            docs={docs}
            exams={exams}
            activeExamId={activeExamId}
            onSelectExam={setActiveExamId}
            onDataChanged={(eid) => refreshAll(undefined, eid)}
            notify={notify}
          />
        )}

        {tab === 'analysis' && <AnalysisView report={report} comparison={comparison} notify={notify} />}

        {tab === 'puko' && (
          <ImprovementsView
            course={activeCourse}
            docs={docs}
            report={report}
            improvements={improvements}
            onRefresh={() => refreshAll()}
            notify={notify}
          />
        )}

        {tab === 'account' && !DEMO && <AccountView user={user} notify={notify} />}

        {tab === 'users' && !DEMO && user.rol === 'Yonetici' && (
          <UsersView currentUserId={user.id} courses={courses} onCoursesChanged={() => refreshAll()} notify={notify} />
        )}
      </main>

      <footer className="bottom-strip">
        <span>{user.adSoyad}</span>
        <span>Sınav Analizi ve Sürekli İyileştirme Sistemi</span>
        <span>{user.eposta}</span>
      </footer>

      {toast && (
        <div role="status" className={`toast ${toast.isError ? 'error' : ''}`}>
          {toast.msg}
        </div>
      )}
    </div>
  );
}
