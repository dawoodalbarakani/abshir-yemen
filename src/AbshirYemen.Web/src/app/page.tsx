import Link from "next/link";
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
        <Link className="brand" href="/">أبشر <span>اليمن</span></Link>
        <nav aria-label="التنقل الرئيسي">
          <Link href="/services">دليل الخدمات</Link>
          <Link href="/login">تسجيل الدخول</Link>
        </nav>
      </header>
      <section className="hero">
        <div className="hero-copy">
          <p className="eyebrow">منصة خدمات رقمية مستقلة</p>
          <h1>خدماتك أقرب،<br />وخطواتك أوضح.</h1>
          <p className="lead">اكتشف الخدمات المتاحة، تابع طلباتك، وتعرّف على متطلبات كل خدمة من مكان واحد.</p>
          <Link className="primary-link" href="/services">استكشف الخدمات <span aria-hidden="true">←</span></Link>
        </div>
        <div className="hero-panel" aria-label="مزايا المنصة">
          <div className="panel-mark">أ</div>
          <p className="panel-kicker">أبشر اليمن</p>
          <h2>خدمات واضحة<br />بمسارات موثوقة</h2>
          <div className="panel-rule" />
          <p>منصة خاصة تربط المستخدم بالخدمات الرقمية ومقدميها.</p>
        </div>
      </section>
      <section className="section" id="services">
        <div className="section-heading">
          <div><p className="eyebrow">ابدأ من هنا</p><h2>الخدمات المتاحة</h2></div>
          <Link href="/services" className="text-link">عرض الدليل كاملاً</Link>
        </div>
        {unavailable ? <p className="notice">دليل الخدمات غير متاح حالياً. تحقق من تشغيل واجهة API ثم أعد المحاولة.</p> : services.length === 0 ? <p className="notice">سيتم عرض الخدمات هنا عند إضافتها إلى الدليل.</p> : (
          <div className="service-grid">
            {services.slice(0, 6).map((service) => (
              <article className="service-card" key={service.id}>
                <span className="service-type">{deliveryLabels[service.deliveryType]}</span>
                <h3>{service.nameAr}</h3>
                <p>{service.descriptionAr}</p>
                <small>مقدم الخدمة: {service.providerName}</small>
              </article>
            ))}
          </div>
        )}
      </section>
      <footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer>
    </main>
  );
}
