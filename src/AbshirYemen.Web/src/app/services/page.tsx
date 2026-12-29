import Link from "next/link";
import { getServices } from "@/lib/api";

const labels = { Platform: "تقدمها المنصة", Partner: "عبر شريك", GuidanceOnly: "إرشادية" } as const;

export default async function ServicesPage() {
  let services;
  try {
    services = await getServices();
  } catch {
    services = null;
  }

  return (
    <main className="page-shell">
      <header className="topbar"><Link className="brand" href="/">أبشر <span>اليمن</span></Link><Link href="/">الرئيسية</Link></header>
      <section className="section page-content">
        <p className="eyebrow">دليل الخدمات</p>
        <h1>اختر الخدمة المناسبة</h1>
        <p className="lead">تعرّف على مقدم كل خدمة وطبيعتها قبل بدء الطلب.</p>
        {services === null ? <p className="notice">تعذر الاتصال بالخدمات. تأكد من تشغيل API وإعداد NEXT_PUBLIC_API_BASE_URL.</p> : services.length === 0 ? <p className="notice">لا توجد خدمات منشورة حالياً.</p> : (
          <div className="service-grid">
            {services.map((service) => <article className="service-card" key={service.id}>
              <span className="service-type">{labels[service.deliveryType]}</span>
              <h2>{service.nameAr}</h2>
              <p>{service.descriptionAr}</p>
              <small>مقدم الخدمة: {service.providerName}</small>
            </article>)}
          </div>
        )}
      </section>
      <footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer>
    </main>
  );
}
