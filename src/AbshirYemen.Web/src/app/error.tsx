"use client";

import { useEffect } from "react";
import { Button } from "@/components/ui/button";

export default function ErrorPage({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    console.error("Abshir Yemen page error", error.digest ?? "unhandled");
  }, [error]);

  return (
    <main className="auth-shell error-shell">
      <section className="auth-card" role="alert">
        <p className="eyebrow">حدث خطأ غير متوقع</p>
        <h1>لم نتمكن من إكمال طلبك</h1>
        <p className="lead">لم تُحذف بياناتك المحفوظة. يمكنك إعادة المحاولة أو العودة إلى الصفحة الرئيسية.</p>
        <div className="error-actions">
          <Button onClick={reset}>إعادة المحاولة</Button>
          <a className="text-link" href="/">العودة للرئيسية</a>
        </div>
      </section>
    </main>
  );
}
