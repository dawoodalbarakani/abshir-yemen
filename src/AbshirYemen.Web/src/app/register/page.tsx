"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";

export default function RegisterPage() {
  const router = useRouter();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(""); setBusy(true);
    try {
      const response = await fetch("/api/auth/register", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ email, password }) });
      const result = await response.json().catch(() => ({})) as { message?: string; errors?: Record<string, string[]> };
      const details = Object.values(result.errors ?? {}).flat().join(" ");
      if (!response.ok) throw new Error(result.message ?? (details || "تعذر إنشاء الحساب."));
      router.push("/login?registered=1");
    } catch (cause) { setError(cause instanceof Error ? cause.message : "حدث خطأ غير متوقع."); }
    finally { setBusy(false); }
  }

  return <main className="auth-shell"><Link className="brand" href="/">أبشر <span>اليمن</span></Link><section className="auth-card"><p className="eyebrow">حساب جديد</p><h1>إنشاء حساب</h1><p className="lead">أنشئ حساباً لمتابعة طلباتك واستخدام الخدمات المتاحة.</p><form onSubmit={submit} className="auth-form"><label>البريد الإلكتروني<input type="email" autoComplete="email" required value={email} onChange={event => setEmail(event.target.value)} /></label><label>كلمة المرور<input type="password" autoComplete="new-password" minLength={10} required value={password} onChange={event => setPassword(event.target.value)} /><small>10 أحرف على الأقل، مع حرف كبير وصغير ورقم ورمز.</small></label>{error && <p className="form-error" role="alert">{error}</p>}<button className="primary-link" disabled={busy}>{busy ? "جارٍ إنشاء الحساب..." : "إنشاء الحساب"}</button></form><p className="auth-foot">لديك حساب؟ <Link href="/login">تسجيل الدخول</Link></p></section></main>;
}
