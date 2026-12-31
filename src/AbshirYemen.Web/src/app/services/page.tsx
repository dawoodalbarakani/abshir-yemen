import Link from "next/link";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { EmptyState } from "@/components/ui/empty-state";
import { getServices } from "@/lib/api";

const labels = { Platform: "تقدمها المنصة", Partner: "عبر شريك", GuidanceOnly: "إرشادية" } as const;

export default async function ServicesPage() {
  let services;
  try { services = await getServices(); } catch { services = null; }

  return (
    <main className="page-shell">
      <header className="topbar">
        <Link className="brand" href="/">أبشر <span>اليمن</span></Link>
        <nav aria-label="التنقل الرئيسي"><Link href="/">الرئيسية</Link><Link href="/login">تسجيل الدخول</Link></nav>
      </header>
      <section className="section page-content" aria-labelledby="services-title">
        <p className="eyebrow">دليل الخدمات</p>
        <h1 id="services-title">اختر الخدمة المناسبة</h1>
        <p className="lead">تعرّف على مقدم كل خدمة وطبيعتها ومتطلباتها قبل بدء الطلب.</p>
        {services === null ? (
          <EmptyState title="تعذر تحميل دليل الخدمات" description="تحقق من اتصال الخدمة ثم أعد المحاولة." />
        ) : services.length === 0 ? (
          <EmptyState title="لا توجد خدمات منشورة حالياً" description="سيظهر الدليل هنا عند نشر الخدمات المعتمدة ومعلومات مقدميها." />
        ) : (
          <div className="service-grid">
            {services.map(service => (
              <Card className="service-card" key={service.id}>
                <Badge variant={service.deliveryType === "Platform" ? "success" : "muted"}>{labels[service.deliveryType]}</Badge>
                <h2>{service.nameAr}</h2>
                <p>{service.descriptionAr}</p>
                <div className="service-card__footer">
                  <small>مقدم الخدمة: {service.providerName}</small>
                  <Link href={`/services/${service.slug}`}>عرض التفاصيل <span aria-hidden="true">←</span></Link>
                </div>
              </Card>
            ))}
          </div>
        )}
      </section>
      <footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer>
    </main>
  );
}
