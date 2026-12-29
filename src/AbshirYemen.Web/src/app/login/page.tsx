"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";

export default function LoginPage() {
  const router = useRouter();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError(""); setBusy(true);
    try {
      const response = await fetch("/api/auth/login", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ email, password }) });
      const result = await response.json() as { message?: string };
      if (!response.ok) throw new Error(result.message ?? "تعذر تسجيل الدخول.");
      router.push("/dashboard"); router.refresh();
    } catch (cause) { setError(cause instanceof Error ? cause.message : "حدث خطأ غير متوقع."); }
    finally { setBusy(false); }
  }

  return <main className="auth-shell"><Link className="brand" href="/">أبشر <span>اليمن</span></Link><section className="auth-card"><p className="eyebrow">مرحباً بعودتك</p><h1>تسجيل الدخول</h1><p className="lead">ادخل إلى حسابك لمتابعة طلباتك وخدماتك.</p><form onSubmit={submit} className="auth-form"><label>البريد الإلكتروني<input type="email" autoComplete="email" required value={email} onChange={event => setEmail(event.target.value)} /></label><label>كلمة المرور<input type="password" autoComplete="current-password" required value={password} onChange={event => setPassword(event.target.value)} /></label>{error && <p className="form-error" role="alert">{error}</p>}<button className="primary-link" disabled={busy}>{busy ? "جارٍ الدخول..." : "تسجيل الدخول"}</button></form><p className="auth-foot">ليس لديك حساب؟ <Link href="/register">إنشاء حساب جديد</Link></p></section></main>;
}
