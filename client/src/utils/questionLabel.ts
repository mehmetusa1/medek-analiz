/** Soru etiketi: konu girilmişse "S3 · SQL JOIN", girilmemişse (ya da varsayılan "Soru 3" ise) "Soru 3". */
export function questionLabel(soruNo: number, baslik?: string | null): string {
  const t = (baslik ?? '').trim();
  if (t === '' || t.toLowerCase() === `soru ${soruNo}`) return `Soru ${soruNo}`;
  return `S${soruNo} · ${t}`;
}
