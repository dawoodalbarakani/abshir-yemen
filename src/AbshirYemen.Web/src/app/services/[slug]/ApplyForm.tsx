"use client";

import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";

export default function ApplyForm({ serviceId }: { serviceId: string }) {
  const router = useRouter();
  const [fullName, setFullName] = useState("");
  const [phone, setPhone] = useState("");
  const [notes, setNotes] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(""); setBusy(true);
    try {
      const response = await fetch("/api/applications", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ serviceId, answers: { fullName, phone, notes } }) });
      const result = await response.json() as { id?: string; message?: string };
      if (response.status === 401) { router.push("/login"); return; }
      if (!response.ok) throw new Error(result.message ?? "تعذر إرسال الطلب.");
      router.push("/dashboard?submitted=1"); router.refresh();
    } catch (cause) { setError(cause instanceof Error ? cause.message : "حدث خطأ غير متوقع."); }
    finally { setBusy(false); }
  }

  return <form onSubmit={submit} className="auth-form application-form"><label>الاسم الكامل<input required maxLength={160} value={fullName} onChange={event => setFullName(event.target.value)} /></label><label>رقم الهاتف<input type="tel" maxLength={30} value={phone} onChange={event => setPhone(event.target.value)} /></label><label>ملاحظات إضافية<textarea rows={4} maxLength={2000} value={notes} onChange={event => setNotes(event.target.value)} /></label>{error && <p className="form-error" role="alert">{error}</p>}<button className="primary-link" disabled={busy}>{busy ? "جارٍ إرسال الطلب..." : "إرسال الطلب"}</button></form>;
}
