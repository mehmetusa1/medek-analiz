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
} from './types';

async function request<T>(url: string, init?: RequestInit): Promise<T> {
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
  login: (eposta: string, parola: string) =>
    request<User>('/api/auth/login', { method: 'POST', body: JSON.stringify({ eposta, parola }) }),
  logout: () => request<{ ok: boolean }>('/api/auth/logout', { method: 'POST' }),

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
