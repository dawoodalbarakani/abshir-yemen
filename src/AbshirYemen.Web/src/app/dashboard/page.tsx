import Link from "next/link";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";

interface ApplicationSummary { id: string; serviceId: string; status: string; createdAt: string; }
interface NotificationSummary { id: string; title: string; body: string; createdAt: string; readAt: string | null; }

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

export default async function DashboardPage() {
  const cookieStore = await cookies();
  const token = cookieStore.get("abshir_access")?.value;
  if (!token) redirect("/login");
  const headers = { authorization: `Bearer ${token}` };
  const [applicationsResponse, notificationsResponse] = await Promise.all([
    fetch(`${apiBaseUrl}/api/v1/applications`, { headers, cache: "no-store" }),
    fetch(`${apiBaseUrl}/api/v1/notifications`, { headers, cache: "no-store" }),
  ]);
  if (applicationsResponse.status === 401 || notificationsResponse.status === 401) redirect("/login");
  const applications = applicationsResponse.ok ? await applicationsResponse.json() as ApplicationSummary[] : [];
  const notifications = notificationsResponse.ok ? await notificationsResponse.json() as NotificationSummary[] : [];

  return <main className="page-shell"><header className="topbar"><Link className="brand" href="/">أبشر <span>اليمن</span></Link><nav><Link href="/services">دليل الخدمات</Link><form action="/api/auth/logout" method="post"><button className="plain-button">تسجيل الخروج</button></form></nav></header><section className="section page-content"><p className="eyebrow">مساحتك الشخصية</p><h1>لوحة المستخدم</h1><p className="lead">تابع حالة طلباتك وتنبيهات حسابك من مكان واحد.</p><div className="stats-grid"><article className="stat-card"><span>إجمالي الطلبات</span><strong>{applications.length}</strong></article><article className="stat-card"><span>التنبيهات</span><strong>{notifications.length}</strong></article><article className="stat-card"><span>غير المقروءة</span><strong>{notifications.filter(item => !item.readAt).length}</strong></article></div><div className="dashboard-columns"><section><h2>طلباتي</h2>{applications.length === 0 ? <p className="notice">لا توجد طلبات بعد. تصفح دليل الخدمات للبدء.</p> : applications.map(item => <article className="list-card" key={item.id}><strong>طلب #{item.id.slice(0, 8)}</strong><span>{item.status}</span><small>{new Date(item.createdAt).toLocaleDateString("ar-YE")}</small></article>)}</section><section><h2>التنبيهات</h2>{notifications.length === 0 ? <p className="notice">لا توجد تنبيهات حالياً.</p> : notifications.slice(0, 8).map(item => <article className="list-card" key={item.id}><strong>{item.title}</strong><p>{item.body}</p><small>{new Date(item.createdAt).toLocaleDateString("ar-YE")}</small></article>)}</section></div></section><footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer></main>;
}
