import Link from "next/link";
import { notFound } from "next/navigation";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import ApplyForm from "./ApplyForm";
import type { ServiceSummary } from "@/lib/api";

interface ServiceRequirement {
  id: string;
  nameAr: string;
  descriptionAr: string;
  isRequired: boolean;
  maxFileSizeBytes: number;
}
const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";
const labels = { Platform: "تقدمها المنصة", Partner: "عبر شريك", GuidanceOnly: "إرشادية" } as const;

export default async function ServiceDetailsPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const [response, requirementsResponse] = await Promise.all([
    fetch(`${apiBaseUrl}/api/v1/services/${encodeURIComponent(slug)}`, { next: { revalidate: 60 } }),
    fetch(`${apiBaseUrl}/api/v1/services/${encodeURIComponent(slug)}/requirements`, { next: { revalidate: 60 } }),
  ]);
  if (response.status === 404) notFound();
  if (!response.ok) throw new Error("تعذر تحميل تفاصيل الخدمة.");
  const service = await response.json() as ServiceSummary;
  const requirements = requirementsResponse.ok
    ? await requirementsResponse.json() as ServiceRequirement[]
    : null;

  return (
    <main className="page-shell">
      <header className="topbar">
        <Link className="brand" href="/">أبشر <span>اليمن</span></Link>
        <nav aria-label="التنقل الرئيسي"><Link href="/services">دليل الخدمات</Link><Link href="/login">تسجيل الدخول</Link></nav>
      </header>
      <section className="section page-content" aria-labelledby="service-title">
        <Link href="/services" className="text-link">العودة إلى دليل الخدمات</Link>
        <p className="eyebrow service-detail__eyebrow"><Badge variant={service.deliveryType === "Platform" ? "success" : "muted"}>{labels[service.deliveryType]}</Badge></p>
        <h1 id="service-title">{service.nameAr}</h1>
        <p className="lead">{service.descriptionAr}</p>
        <p className="provider-line">مقدم الخدمة: <strong>{service.providerName}</strong></p>

        <div className="application-layout">
          <Card className="application-panel">
            <h2>تقديم طلب</h2>
            <p className="form-intro">أدخل بياناتك الأساسية لإرسال طلب الخدمة. قد تطلب الجهة المقدمة مستندات إضافية لاحقاً.</p>
            <ApplyForm serviceId={service.id} />
          </Card>
          <aside className="service-aside">
            <Card className="service-requirements">
              <h2>متطلبات الخدمة</h2>
              {requirements === null ? (
                <p className="form-intro">تعذر تحميل قائمة المتطلبات حالياً. يمكنك مراجعتها مع مقدم الخدمة قبل الإرسال.</p>
              ) : requirements.length === 0 ? (
                <p className="form-intro">لم تُحدد متطلبات إضافية لهذه الخدمة حتى الآن.</p>
              ) : (
                <ul className="requirement-list">
                  {requirements.map(item => (
                    <li key={item.id}>
                      <div><strong>{item.nameAr}</strong><Badge variant={item.isRequired ? "warning" : "muted"}>{item.isRequired ? "مطلوب" : "اختياري"}</Badge></div>
                      <p>{item.descriptionAr}</p>
                      {item.maxFileSizeBytes > 0 ? <small>الحد الأقصى للملف: {Math.max(1, Math.round(item.maxFileSizeBytes / 1024 / 1024))} ميجابايت</small> : null}
                    </li>
                  ))}
                </ul>
              )}
            </Card>
            <p className="notice"><strong>تنبيه:</strong> أبشر اليمن منصة خاصة مستقلة. مقدم الخدمة الموضح هو المسؤول عن تقديم الخدمة وقراراتها.</p>
          </aside>
        </div>
      </section>
      <footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer>
    </main>
  );
}
