import type {
  CourseComparison,
  CourseSummary,
  DocItem,
  ExamAnalysisReport,
  ExamDetail,
  ExamScoreGrid,
  ExamSummary,
  ExcelImportResult,
  ImprovementItem,
  MatrixCell,
  MatrixResponse,
  ProgramCiktisi,
  ProgramItem,
  StudentItem,
  Thresholds,
  User,
  UserListItem,
} from './types';

// ---- Çevrimiçi demo (GitHub Pages): sunucu yok, veriler public/demo/data.json içinden okunur ----
export const DEMO = import.meta.env.VITE_DEMO === 'true';
const DEMO_BASE = `${import.meta.env.BASE_URL}demo/`;
const DEMO_USERS: Record<string, User> = {
  'hoca@medek.edu.tr': { id: 2, adSoyad: 'Öğr. Gör. Mehmet Yılmaz', eposta: 'hoca@medek.edu.tr', rol: 'OgretimElemani' },
  'admin@medek.edu.tr': { id: 1, adSoyad: 'Dr. Öğr. Üyesi Ayşe Kaya', eposta: 'admin@medek.edu.tr', rol: 'Yonetici' },
};
let demoData: Promise<Record<string, unknown>> | null = null;

/** İndirme bağlantıları: gerçek sürümde API, demoda önceden üretilmiş dosya. */
export function downloadUrl(kind: 'pdf' | 'excel' | 'template', examId: number): string {
  if (!DEMO) {
    return kind === 'template' ? `/api/exams/${examId}/scores/template` : `/api/exams/${examId}/export/${kind}`;
  }
  return `${DEMO_BASE}${kind === 'pdf' ? `exam-${examId}.pdf` : kind === 'excel' ? `exam-${examId}.xlsx` : `sablon-${examId}.xlsx`}`;
}

async function demoRequest<T>(url: string, init?: RequestInit): Promise<T> {
  const method = (init?.method ?? 'GET').toUpperCase();

  if (url === '/api/auth/login') {
    const { eposta, parola } = JSON.parse(String(init?.body ?? '{}'));
    const user = DEMO_USERS[String(eposta).trim().toLowerCase()];
    if (!user || parola !== 'Medek2026!') throw new Error('E-posta veya parola hatalı.');
    sessionStorage.setItem('medekDemoUser', user.eposta);
    return user as T;
  }
  if (url === '/api/auth/hints') {
    return { demoHesaplar: true } as T;
  }
  if (url === '/api/auth/logout') {
    sessionStorage.removeItem('medekDemoUser');
    return { ok: true } as T;
  }
  if (url === '/api/auth/me') {
    const user = DEMO_USERS[sessionStorage.getItem('medekDemoUser') ?? ''];
    if (!user) throw new Error('Oturum yok.');
    return user as T;
  }
  if (method !== 'GET') {
    throw new Error('Bu çevrimiçi demo salt okunurdur; değişiklikler kaydedilmez. Tam sürüm için depodaki BASLAT.bat ile yerelde çalıştırın.');
  }

  demoData ??= fetch(`${DEMO_BASE}data.json`).then((r) => r.json());
  const data = await demoData;
  if (!(url in data)) throw new Error('Bu veri demo sürümünde yok.');
  return data[url] as T;
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  if (DEMO) return demoRequest<T>(url, init);
  const res = await fetch(url, {
    credentials: 'include',
    ...init,
    headers: {
      ...(init?.body && !(init.body instanceof FormData) ? { 'Content-Type': 'application/json' } : {}),
      ...(init?.headers ?? {}),
    },
  });

  if (!res.ok) {
    let msg = `İstek başarısız (${res.status})`;
    try {
      const data = await res.json();
      if (data?.message) msg = data.message;
    } catch {
      // ignore non-JSON body
    }
    throw new Error(msg);
  }

  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const api = {
  // Auth
  me: () => request<User>('/api/auth/me'),
  loginHints: () => request<{ demoHesaplar: boolean }>('/api/auth/hints'),
  login: (eposta: string, parola: string) =>
    request<User>('/api/auth/login', { method: 'POST', body: JSON.stringify({ eposta, parola }) }),
  logout: () => request<{ ok: boolean }>('/api/auth/logout', { method: 'POST' }),
  changePassword: (mevcutParola: string, yeniParola: string) =>
    request<{ ok: boolean }>('/api/auth/change-password', {
      method: 'POST',
      body: JSON.stringify({ mevcutParola, yeniParola }),
    }),

  // Kullanıcı yönetimi (yalnızca yönetici)
  getUsers: () => request<UserListItem[]>('/api/users'),
  createUser: (body: { adSoyad: string; eposta: string; rol: string; parola: string }) =>
    request<UserListItem>('/api/users', { method: 'POST', body: JSON.stringify(body) }),
  resetUserPassword: (id: number, yeniParola: string) =>
    request<{ ok: boolean }>(`/api/users/${id}/reset-password`, { method: 'POST', body: JSON.stringify({ yeniParola }) }),
  deleteUser: (id: number) => request<void>(`/api/users/${id}`, { method: 'DELETE' }),
  assignInstructor: (courseId: number, kullaniciId: number | null) =>
    request<{ ok: boolean }>(`/api/courses/${courseId}/instructor`, { method: 'PUT', body: JSON.stringify({ kullaniciId }) }),

  // Programs & PÇ
  getPrograms: () => request<ProgramItem[]>('/api/programs'),
  createProgram: (body: { kod: string; programAdi: string; bolumAdi: string }) =>
    request<ProgramItem>('/api/programs', { method: 'POST', body: JSON.stringify(body) }),
  getPcs: (programId: number) => request<ProgramCiktisi[]>(`/api/programs/${programId}/pcs`),
  createPc: (programId: number, body: { kod: string; aciklama: string; sira: number }) =>
    request<ProgramCiktisi>(`/api/programs/${programId}/pcs`, { method: 'POST', body: JSON.stringify(body) }),
  deletePc: (id: number) => request<void>(`/api/pcs/${id}`, { method: 'DELETE' }),

  // Courses & DÖÇ
  getCourses: () => request<CourseSummary[]>('/api/courses'),
  createCourse: (body: {
    programId: number;
    kod: string;
    ad: string;
    akademikYil: string;
    donem: string;
    kredi: number;
    akts: number;
  }) => request<CourseSummary>('/api/courses', { method: 'POST', body: JSON.stringify(body) }),
  deleteCourse: (id: number) => request<void>(`/api/courses/${id}`, { method: 'DELETE' }),
  updateThresholds: (courseId: number, body: Thresholds) =>
    request<Thresholds>(`/api/courses/${courseId}/thresholds`, { method: 'PUT', body: JSON.stringify(body) }),

  getDocs: (courseId: number) => request<DocItem[]>(`/api/courses/${courseId}/docs`),
  createDoc: (
    courseId: number,
    body: { kod: string; aciklama: string; iliskiliKonu: string; hedefKazanimYuzdesi: number; sira: number }
  ) => request<DocItem>(`/api/courses/${courseId}/docs`, { method: 'POST', body: JSON.stringify(body) }),
  deleteDoc: (id: number) => request<void>(`/api/docs/${id}`, { method: 'DELETE' }),

  // Matrix
  getMatrix: (courseId: number) => request<MatrixResponse>(`/api/courses/${courseId}/matrix`),
  saveMatrix: (courseId: number, hucreler: MatrixCell[]) =>
    request<{ ok: boolean }>(`/api/courses/${courseId}/matrix`, {
      method: 'PUT',
      body: JSON.stringify({ hucreler }),
    }),

  // Exams & Students & Scores
  getExams: (courseId: number) => request<ExamSummary[]>(`/api/courses/${courseId}/exams`),
  getExam: (examId: number) => request<ExamDetail>(`/api/exams/${examId}`),
  createExam: (
    courseId: number,
    body: {
      ad: string;
      tur: string;
      tarih: string;
      akademikYil: string;
      donem: string;
      sorular: { soruNo: number; baslik: string; maksimumPuan: number; katkilar: { docId: number; katkiYuzdesi: number }[] }[];
    }
  ) => request<ExamDetail>(`/api/courses/${courseId}/exams`, { method: 'POST', body: JSON.stringify(body) }),
  updateExam: (
    examId: number,
    body: {
      ad: string;
      tur: string;
      tarih: string;
      akademikYil: string;
      donem: string;
      sorular: { soruNo: number; baslik: string; maksimumPuan: number; katkilar: { docId: number; katkiYuzdesi: number }[] }[];
    }
  ) => request<ExamDetail>(`/api/exams/${examId}`, { method: 'PUT', body: JSON.stringify(body) }),
  deleteExam: (examId: number) => request<void>(`/api/exams/${examId}`, { method: 'DELETE' }),

  getStudents: (courseId: number) => request<StudentItem[]>(`/api/courses/${courseId}/students`),
  createStudent: (courseId: number, body: { ogrenciNo: string; adSoyad: string }) =>
    request<StudentItem>(`/api/courses/${courseId}/students`, { method: 'POST', body: JSON.stringify(body) }),
  deleteStudent: (id: number) => request<void>(`/api/students/${id}`, { method: 'DELETE' }),

  getScores: (examId: number) => request<ExamScoreGrid>(`/api/exams/${examId}/scores`),
  saveScores: (examId: number, puanlar: { ogrenciId: number; soruId: number; alinanPuan: number | null }[]) =>
    request<{ ok: boolean; saved: number }>(`/api/exams/${examId}/scores`, {
      method: 'PUT',
      body: JSON.stringify({ puanlar }),
    }),
  importScoresExcel: (examId: number, file: File) => {
    const fd = new FormData();
    fd.append('file', file);
    return request<ExcelImportResult>(`/api/exams/${examId}/scores/import`, { method: 'POST', body: fd });
  },

  // Analysis & Exports & PUKÖ
  getExamAnalysis: (examId: number) => request<ExamAnalysisReport>(`/api/exams/${examId}/analysis`),
  getCourseComparison: (courseId: number) => request<CourseComparison>(`/api/courses/${courseId}/comparison`),
  saveSnapshot: (examId: number) =>
    request<{ id: number; olusturmaTarihi: string }>(`/api/exams/${examId}/analysis/snapshot`, { method: 'POST' }),

  getImprovements: (courseId: number) => request<ImprovementItem[]>(`/api/courses/${courseId}/improvements`),
  createImprovement: (
    courseId: number,
    body: {
      docId: number;
      iliskiliKonu: string;
      faaliyetAciklamasi: string;
      oneriKaynagi: string;
      sorumluKisi: string;
      hedefTarih: string | null;
      durum: string;
      oncekiKazanimYuzdesi: number | null;
      sonrakiKazanimYuzdesi: number | null;
      izlemeNotu: string;
    }
  ) => request<ImprovementItem>(`/api/courses/${courseId}/improvements`, { method: 'POST', body: JSON.stringify(body) }),
  updateImprovement: (
    id: number,
    body: {
      docId: number;
      iliskiliKonu: string;
      faaliyetAciklamasi: string;
      oneriKaynagi: string;
      sorumluKisi: string;
      hedefTarih: string | null;
      durum: string;
      oncekiKazanimYuzdesi: number | null;
      sonrakiKazanimYuzdesi: number | null;
      izlemeNotu: string;
    }
  ) => request<ImprovementItem>(`/api/improvements/${id}`, { method: 'PUT', body: JSON.stringify(body) }),
  deleteImprovement: (id: number) => request<void>(`/api/improvements/${id}`, { method: 'DELETE' }),
  autoSuggestImprovements: (examId: number) =>
    request<ImprovementItem[]>(`/api/exams/${examId}/improvements/auto-suggest`, { method: 'POST' }),
};
