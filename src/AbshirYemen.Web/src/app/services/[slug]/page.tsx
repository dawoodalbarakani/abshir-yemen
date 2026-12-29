import Link from "next/link";
import { notFound } from "next/navigation";
import ApplyForm from "./ApplyForm";
import type { ServiceSummary } from "@/lib/api";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";
const labels = { Platform: "تقدمها المنصة", Partner: "عبر شريك", GuidanceOnly: "إرشادية" } as const;

export default async function ServiceDetailsPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const response = await fetch(`${apiBaseUrl}/api/v1/services/${encodeURIComponent(slug)}`, { next: { revalidate: 60 } });
  if (response.status === 404) notFound();
  if (!response.ok) throw new Error("تعذر تحميل تفاصيل الخدمة.");
  const service = await response.json() as ServiceSummary;

  return <main className="page-shell"><header className="topbar"><Link className="brand" href="/">أبشر <span>اليمن</span></Link><nav><Link href="/services">دليل الخدمات</Link><Link href="/login">تسجيل الدخول</Link></nav></header><section className="section page-content"><Link href="/services" className="text-link">العودة إلى دليل الخدمات</Link><p className="eyebrow" style={{ marginTop: 28 }}>{labels[service.deliveryType]}</p><h1>{service.nameAr}</h1><p className="lead">{service.descriptionAr}</p><p className="provider-line">مقدم الخدمة: <strong>{service.providerName}</strong></p><div className="application-layout"><section><h2>تقديم طلب</h2><p className="form-intro">أدخل بياناتك الأساسية لإرسال طلب الخدمة. قد تطلب الجهة المقدمة مستندات إضافية لاحقاً.</p><ApplyForm serviceId={service.id} /></section><aside className="notice"><strong>قبل الإرسال</strong><p>تأكد من صحة بيانات التواصل. سيتم تسجيل الطلب في حسابك لتتمكن من متابعة حالته.</p></aside></div></section><footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer></main>;
}
