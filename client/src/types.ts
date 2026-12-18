export interface User {
  id: number;
  adSoyad: string;
  eposta: string;
  rol: string;
}

export interface UserListItem {
  id: number;
  adSoyad: string;
  eposta: string;
  rol: string;
  dersSayisi: number;
  olusturmaTarihi: string;
}

export interface Thresholds {
  cokIyi: number;
  yeterli: number;
  gelistirilmeli: number;
}

export interface ProgramItem {
  id: number;
  kod: string;
  programAdi: string;
  bolumAdi: string;
}

export interface ProgramCiktisi {
  id: number;
  programId: number;
  kod: string;
  aciklama: string;
  sira: number;
}

export interface CourseSummary {
  id: number;
  programId: number;
  programAdi: string;
  bolumAdi: string;
  kod: string;
  ad: string;
  akademikYil: string;
  donem: string;
  kredi: number;
  akts: number;
  ogretimElemani: string;
  esikler: Thresholds;
  docSayisi: number;
  sinavSayisi: number;
  ogrenciSayisi: number;
  ogretimElemaniId?: number | null;
}

export interface DocItem {
  id: number;
  dersId: number;
  kod: string;
  aciklama: string;
  iliskiliKonu: string;
  hedefKazanimYuzdesi: number;
  sira: number;
}

export interface MatrixCell {
  docId: number;
  pcId: number;
  iliskiAgirligi: number;
}

export interface MatrixResponse {
  dersId: number;
  docler: DocItem[];
  pcler: ProgramCiktisi[];
  hucreler: MatrixCell[];
}

export interface QuestionDocInput {
  docId: number;
  katkiYuzdesi: number;
}

export interface QuestionItem {
  id: number;
  soruNo: number;
  baslik: string;
  maksimumPuan: number;
  katkilar: QuestionDocInput[];
}

export interface ExamSummary {
  id: number;
  dersId: number;
  ad: string;
  tur: string;
  tarih: string;
  akademikYil: string;
  donem: string;
  toplamPuan: number;
  soruSayisi: number;
}

export interface ExamDetail extends Omit<ExamSummary, 'soruSayisi'> {
  sorular: QuestionItem[];
}

export interface StudentItem {
  id: number;
  dersId: number;
  ogrenciNo: string;
  adSoyad: string;
}

export interface ScoreCell {
  ogrenciId: number;
  soruId: number;
  alinanPuan: number | null;
  degerlendirmeDurumu: string;
}

export interface ExamScoreGrid {
  sinavId: number;
  sinavAd: string;
  ogrenciler: StudentItem[];
  sorular: QuestionItem[];
  puanlar: ScoreCell[];
}

export interface ExcelImportResult {
  islenenHucre: number;
  eklenenOgrenci: number;
  uyarilar: string[];
}

export interface QuestionAnalysis {
  soruId: number;
  soruNo: number;
  baslik: string;
  maksimumPuan: number;
  degerlendirilenOgrenciSayisi: number;
  bosBirakilanSayisi: number;
  ortalamaPuan: number | null;
  basariYuzdesi: number | null;
  olculdu: boolean;
  basariSirasi: number | null;
  iliskiliDocler: { docId: number; docKod: string; katkiYuzdesi: number }[];
}

export interface DocAnalysis {
  docId: number;
  kod: string;
  aciklama: string;
  iliskiliKonu: string;
  hedefKazanimYuzdesi: number;
  olculdu: boolean;
  kazanimYuzdesi: number | null;
  durumSeviyesi: 'cok_iyi' | 'yeterli' | 'gelistirilmeli' | 'kritik' | 'olculmedi';
  durumEtiketi: string;
  hedefinAltinda: boolean;
  iliskiliSoruSayisi: number;
  oncelikSirasi: number;
  onerilenFaaliyet: string;
}

export interface PcAnalysis {
  pcId: number;
  kod: string;
  aciklama: string;
  olculdu: boolean;
  katkiYuzdesi: number | null;
  toplamIliskiAgirligi: number;
  olculenDocSayisi: number;
  durumSeviyesi: 'cok_iyi' | 'yeterli' | 'gelistirilmeli' | 'kritik' | 'olculmedi';
  durumEtiketi: string;
}

export interface ExamAnalysisReport {
  dersId: number;
  dersKod: string;
  dersAd: string;
  programAdi: string;
  bolumAdi: string;
  akademikYil: string;
  donem: string;
  ogretimElemani: string;
  sinavId: number | null;
  sinavAd: string;
  sinavTuru: string;
  sinavTarihi: string | null;
  toplamOgrenciSayisi: number;
  degerlendirilenOgrenciSayisi: number;
  genelBasariOrtalamasi: number | null;
  esikler: Thresholds;
  analizTarihi: string;
  hesaplamaModeliNotu: string;
  soruAnalizleri: QuestionAnalysis[];
  docAnalizleri: DocAnalysis[];
  pcAnalizleri: PcAnalysis[];
  oncelikliIyilestirmeListesi: DocAnalysis[];
}

export interface CourseComparison {
  dersId: number;
  dersKod: string;
  dersAd: string;
  docKodlari: string[];
  sinavlar: {
    sinavId: number;
    sinavAd: string;
    sinavTuru: string;
    tarih: string;
    akademikYil: string;
    donem: string;
    genelOrtalama: number | null;
    docKazanimi: Record<string, number | null>;
  }[];
}

export interface ImprovementItem {
  id: number;
  dersId: number;
  docId: number;
  docKod: string;
  iliskiliKonu: string;
  faaliyetAciklamasi: string;
  oneriKaynagi: string;
  sorumluKisi: string;
  hedefTarih: string | null;
  durum: string;
  oncekiKazanimYuzdesi: number | null;
  sonrakiKazanimYuzdesi: number | null;
  izlemeNotu: string;
  olusturmaTarihi: string;
}
