"use client";

import { FormEvent, useEffect, useState } from "react";

interface Attachment {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: "Uploaded" | "UnderReview" | "Accepted" | "Rejected";
  uploadedAt: string;
  reviewNote: string | null;
}

const statusLabels: Record<Attachment["status"], string> = {
  Uploaded: "تم الرفع",
  UnderReview: "قيد المراجعة",
  Accepted: "مقبول",
  Rejected: "يحتاج إلى تعديل",
};

export default function ApplicationAttachments({ applicationId }: { applicationId: string }) {
  const [items, setItems] = useState<Attachment[]>([]);
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);

  async function refresh() {
    const response = await fetch(`/api/applications/${encodeURIComponent(applicationId)}/attachments`, { cache: "no-store" });
    if (response.status === 401) throw new Error("انتهت الجلسة. يرجى تسجيل الدخول مجدداً.");
    if (!response.ok) throw new Error("تعذر تحميل المرفقات.");
    setItems(await response.json() as Attachment[]);
  }

  useEffect(() => {
    let active = true;
    fetch(`/api/applications/${encodeURIComponent(applicationId)}/attachments`, { cache: "no-store" })
      .then(async response => {
        if (!response.ok) throw new Error("تعذر تحميل المرفقات.");
        return await response.json() as Attachment[];
      })
      .then(data => { if (active) setItems(data); })
      .catch(cause => { if (active) setError(cause instanceof Error ? cause.message : "تعذر تحميل المرفقات."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [applicationId]);

  async function upload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!file) { setError("اختر ملفاً أولاً."); return; }
    setBusy(true); setError("");
    try {
      const body = new FormData();
      body.append("file", file);
      const response = await fetch(`/api/applications/${encodeURIComponent(applicationId)}/attachments`, { method: "POST", body });
      const result = await response.json() as { message?: string; errors?: Record<string, string[]> };
      if (!response.ok) throw new Error(result.message ?? Object.values(result.errors ?? {}).flat()[0] ?? "تعذر رفع الملف.");
      setFile(null);
      const input = document.getElementById(`attachment-${applicationId}`) as HTMLInputElement | null;
      if (input) input.value = "";
      await refresh();
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "حدث خطأ أثناء رفع الملف.");
    } finally { setBusy(false); }
  }

  return (
    <section className="attachment-panel" aria-label="مرفقات الطلب">
      <h3>المستندات والمرفقات</h3>
      <p className="attachment-help">PDF أو PNG أو JPEG، بحد أقصى 10 ميغابايت للملف الواحد.</p>
      <form className="attachment-upload" onSubmit={upload}>
        <label htmlFor={`attachment-${applicationId}`}>إضافة مستند</label>
        <input id={`attachment-${applicationId}`} type="file" accept=".pdf,.png,.jpg,.jpeg,application/pdf,image/png,image/jpeg" onChange={event => setFile(event.target.files?.[0] ?? null)} />
        <button className="secondary-button" type="submit" disabled={busy || !file}>{busy ? "جارٍ الرفع..." : "رفع المستند"}</button>
      </form>
      {error ? <p className="form-error" role="alert">{error}</p> : null}
      {loading ? <p className="attachment-help" aria-live="polite">جارٍ تحميل المرفقات...</p> : items.length === 0 ? <p className="attachment-help">لم تتم إضافة مستندات لهذا الطلب.</p> : (
        <ul className="attachment-list">
          {items.map(item => (
            <li key={item.id}>
              <div><strong>{item.fileName}</strong><small>{Math.ceil(item.sizeBytes / 1024)} كيلوبايت</small></div>
              <span className={`attachment-status attachment-status--${item.status.toLowerCase()}`}>{statusLabels[item.status]}</span>
              {item.reviewNote ? <p>{item.reviewNote}</p> : null}
              <a href={`/api/applications/${encodeURIComponent(applicationId)}/attachments/${encodeURIComponent(item.id)}/content`}>عرض / تنزيل</a>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
