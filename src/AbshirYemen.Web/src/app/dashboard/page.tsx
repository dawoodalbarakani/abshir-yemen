import Link from "next/link";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { EmptyState } from "@/components/ui/empty-state";
import ApplicationAttachments from "@/components/applications/ApplicationAttachments";

interface ApplicationSummary { id: string; serviceId: string; status: string; createdAt: string; }
interface NotificationSummary { id: string; title: string; body: string; createdAt: string; readAt: string | null; }

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";
const dateFormatter = new Intl.DateTimeFormat("ar-YE", { dateStyle: "medium" });
const statusLabels: Record<string, string> = {
  Submitted: "تم الاستلام",
  UnderReview: "قيد المراجعة",
  Approved: "مقبول",
  Rejected: "مرفوض",
  Completed: "مكتمل",
  Cancelled: "ملغي",
};

async function readCollection<T>(path: string, token: string): Promise<T[] | null> {
  try {
    const response = await fetch(`${apiBaseUrl}${path}`, {
      headers: { authorization: `Bearer ${token}` },
      cache: "no-store",
    });
    if (response.status === 401) redirect("/login");
    if (!response.ok) return null;
    return await response.json() as T[];
  } catch (error) {
    if (error && typeof error === "object" && "digest" in error) throw error;
    return null;
  }
}

export default async function DashboardPage() {
  const cookieStore = await cookies();
  const token = cookieStore.get("abshir_access")?.value;
  if (!token) redirect("/login");

  const [applicationsResult, notificationsResult] = await Promise.all([
    readCollection<ApplicationSummary>("/api/v1/applications", token),
    readCollection<NotificationSummary>("/api/v1/notifications", token),
  ]);
  const applications = applicationsResult ?? [];
  const notifications = notificationsResult ?? [];
  const unreadCount = notifications.filter(item => !item.readAt).length;

  return (
    <main className="page-shell">
      <header className="topbar">
        <Link className="brand" href="/">أبشر <span>اليمن</span></Link>
        <nav aria-label="التنقل الرئيسي">
          <Link href="/services">دليل الخدمات</Link>
          <form action="/api/auth/logout" method="post"><Button variant="ghost" size="small">تسجيل الخروج</Button></form>
        </nav>
      </header>

      <section className="section page-content" aria-labelledby="dashboard-title">
        <p className="eyebrow">مساحتك الشخصية</p>
        <h1 id="dashboard-title">لوحة المستخدم</h1>
        <p className="lead">تابع حالة طلباتك وتنبيهات حسابك من مكان واحد.</p>

        <div className="stats-grid" aria-label="ملخص الحساب">
          <Card className="stat-card"><span>إجمالي الطلبات</span><strong>{applications.length}</strong></Card>
          <Card className="stat-card"><span>التنبيهات</span><strong>{notifications.length}</strong></Card>
          <Card className="stat-card"><span>غير المقروءة</span><strong>{unreadCount}</strong></Card>
        </div>

        <div className="dashboard-columns">
          <section aria-labelledby="applications-title">
            <div className="section-heading section-heading--compact">
              <div><p className="eyebrow">متابعة المعاملات</p><h2 id="applications-title">طلباتي</h2></div>
              <Link href="/services" className="text-link">طلب جديد <span aria-hidden="true">←</span></Link>
            </div>
            {applicationsResult === null ? (
              <EmptyState title="تعذر تحميل الطلبات" description="تحقق من اتصالك ثم أعد تحميل الصفحة." />
            ) : applications.length === 0 ? (
              <EmptyState title="لا توجد طلبات بعد" description="تصفح دليل الخدمات لبدء طلبك الأول." action={<Link className="primary-link" href="/services">استكشف الخدمات</Link>} />
            ) : applications.map(item => (
              <Card className="list-card" key={item.id}>
                <div className="list-card__top"><strong>طلب #{item.id.slice(0, 8)}</strong><Badge variant={item.status === "Approved" || item.status === "Completed" ? "success" : "muted"}>{statusLabels[item.status] ?? item.status}</Badge></div>
                <small>تاريخ التقديم: {dateFormatter.format(new Date(item.createdAt))}</small>
                <ApplicationAttachments applicationId={item.id} />
              </Card>
            ))}
          </section>

          <section aria-labelledby="notifications-title">
            <div className="section-heading section-heading--compact">
              <div><p className="eyebrow">آخر المستجدات</p><h2 id="notifications-title">التنبيهات</h2></div>
              {unreadCount > 0 ? <Badge variant="warning">{unreadCount} غير مقروء</Badge> : null}
            </div>
            {notificationsResult === null ? (
              <EmptyState title="تعذر تحميل التنبيهات" description="تعذر الاتصال بخدمة التنبيهات. حاول مرة أخرى." />
            ) : notifications.length === 0 ? (
              <EmptyState title="أنت على اطلاع" description="ستظهر هنا التنبيهات المتعلقة بطلباتك وحسابك." />
            ) : notifications.slice(0, 8).map(item => (
              <Card className="list-card" key={item.id}>
                <div className="list-card__top"><strong>{item.title}</strong>{!item.readAt ? <Badge variant="warning">جديد</Badge> : null}</div>
                <p>{item.body}</p>
                <small>{dateFormatter.format(new Date(item.createdAt))}</small>
              </Card>
            ))}
          </section>
        </div>
      </section>
      <footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer>
    </main>
  );
}
