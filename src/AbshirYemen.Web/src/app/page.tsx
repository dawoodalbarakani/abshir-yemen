import Link from "next/link";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { EmptyState } from "@/components/ui/empty-state";
import { getServices, type ServiceSummary } from "@/lib/api";

const deliveryLabels = {
  Platform: "خدمة تقدمها المنصة",
  Partner: "خدمة عبر شريك",
  GuidanceOnly: "خدمة إرشادية",
} as const;

export default async function HomePage() {
  let services: ServiceSummary[] = [];
  let unavailable = false;
  try {
    services = await getServices();
  } catch {
    unavailable = true;
  }

  return (
    <main>
      <header className="topbar">
        <Link className="brand" href="/" aria-label="أبشر اليمن - الرئيسية">أبشر <span>اليمن</span></Link>
        <nav aria-label="التنقل الرئيسي">
          <Link href="/services">دليل الخدمات</Link>
          <Link href="/login">تسجيل الدخول</Link>
        </nav>
      </header>

      <section className="hero" aria-labelledby="hero-title">
        <div className="hero-copy">
          <p className="eyebrow">منصة خدمات رقمية مستقلة</p>
          <h1 id="hero-title">خدماتك أقرب،<br />وخطواتك أوضح.</h1>
          <p className="lead">اكتشف الخدمات المتاحة، تابع طلباتك، وتعرّف على متطلبات كل خدمة من مكان واحد.</p>
          <Link className="primary-link" href="/services">استكشف الخدمات <span aria-hidden="true">←</span></Link>
          <p className="hero-trust"><span aria-hidden="true">✓</span> معلومات واضحة عن مقدم كل خدمة قبل التقديم</p>
        </div>
        <div className="hero-panel" aria-label="مزايا المنصة">
          <div className="panel-mark">أ</div>
          <p className="panel-kicker">أبشر اليمن</p>
          <h2>خدمات واضحة<br />بمسارات موثوقة</h2>
          <div className="panel-rule" />
          <p>منصة خاصة تربط المستخدم بالخدمات الرقمية ومقدميها.</p>
          <span className="panel-index" aria-hidden="true">01 / 03</span>
        </div>
      </section>

      <section className="section" id="services" aria-labelledby="services-title">
        <div className="section-heading">
          <div><p className="eyebrow">ابدأ من هنا</p><h2 id="services-title">الخدمات المتاحة</h2><p className="section-subtitle">اختر الخدمة واطّلع على متطلباتها وطريقة تقديمها.</p></div>
          <Link href="/services" className="text-link">عرض الدليل كاملاً <span aria-hidden="true">←</span></Link>
        </div>
        {unavailable ? (
          <EmptyState title="تعذر تحميل دليل الخدمات" description="الخدمة غير متاحة مؤقتاً. حاول مرة أخرى بعد قليل." />
        ) : services.length === 0 ? (
          <EmptyState title="سيتم نشر الخدمات قريباً" description="نعمل على تجهيز دليل الخدمات ومعلومات مقدميها." />
        ) : (
          <div className="service-grid">
            {services.slice(0, 6).map((service) => (
              <Card className="service-card" key={service.id}>
                <Badge variant={service.deliveryType === "Platform" ? "success" : "muted"}>{deliveryLabels[service.deliveryType]}</Badge>
                <h3>{service.nameAr}</h3>
                <p>{service.descriptionAr}</p>
                <div className="service-card__footer">
                  <small>مقدم الخدمة: {service.providerName}</small>
                  <Link href={`/services/${service.slug}`} aria-label={`تفاصيل خدمة ${service.nameAr}`}>التفاصيل <span aria-hidden="true">←</span></Link>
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
