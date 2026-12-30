"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import Link from "next/link";

interface WorkItem {
  id: string; serviceId: string; userId: string; status: string; createdAt: string;
  assignedToUserId: string; assignedAt: string; note: string | null;
}
interface Timeline {
  events: Array<{ id: string; fromStatus: string; toStatus: string; actorUserId: string; note: string | null; occurredAt: string }>;
  assignment: { assignedByUserId: string; assignedToUserId: string; note: string | null; assignedAt: string };
}
const statusLabels: Record<string, string> = {
  Submitted: "تم الاستلام", UnderReview: "قيد المراجعة", AwaitingUser: "بانتظار استكمال المستخدم",
  Approved: "مقبول", Rejected: "مرفوض", Completed: "مكتمل", Cancelled: "ملغي",
};
const dateFormat = new Intl.DateTimeFormat("ar-YE", { dateStyle: "medium", timeStyle: "short" });

export default function OrganizationWorkspace({ organizationId }: { organizationId: string }) {
  const [items, setItems] = useState<WorkItem[]>([]);
  const [selected, setSelected] = useState<string>("");
  const [assignee, setAssignee] = useState("");
  const [assignmentNote, setAssignmentNote] = useState("");
  const [documentNote, setDocumentNote] = useState("");
  const [timeline, setTimeline] = useState<Timeline | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");

  const selectedItem = useMemo(() => items.find(item => item.id === selected) ?? null, [items, selected]);
  const queueUrl = `/api/organizations/${encodeURIComponent(organizationId)}/applications`;
  const actionUrl = (id: string, action: string) => `${queueUrl}/${encodeURIComponent(id)}/${action}`;

  const refresh = useCallback(async () => {
    const response = await fetch(queueUrl, { cache: "no-store" });
    if (response.status === 401) { window.location.assign("/login"); return; }
    const payload = await response.json().catch(() => []);
    if (!response.ok) throw new Error(payload.message ?? (response.status === 404 ? "لا تملك صلاحية الوصول إلى مساحة عمل هذه الجهة." : "تعذر تحميل قائمة الطلبات."));
    setItems(payload as WorkItem[]);
  }, [queueUrl]);

  useEffect(() => {
    let active = true;
    refresh().catch(cause => { if (active) setError(cause instanceof Error ? cause.message : "حدث خطأ غير متوقع."); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [refresh]);

  async function loadTimeline(id: string) {
    const response = await fetch(actionUrl(id, "timeline"), { cache: "no-store" });
    const payload = await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(payload.message ?? "تعذر تحميل سجل الطلب.");
    setTimeline(payload as Timeline);
  }

  async function submitAction(action: "assign" | "request-documents") {
    if (!selectedItem) return;
    setBusy(true); setError(""); setMessage("");
    try {
      const body = action === "assign"
        ? { assignedToUserId: assignee.trim(), note: assignmentNote.trim() || null }
        : { note: documentNote.trim() };
      const response = await fetch(actionUrl(selectedItem.id, action), {
        method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(body),
      });
      const payload = await response.json().catch(() => ({}));
      if (!response.ok) throw new Error(payload.message ?? Object.values(payload.errors ?? {}).flat()[0] ?? "تعذر تنفيذ الإجراء.");
      setMessage(action === "assign" ? "تم إسناد الطلب بنجاح." : "تم إرسال طلب استكمال المستندات.");
      if (action === "assign") setAssignmentNote("");
      else setDocumentNote("");
      await refresh();
      await loadTimeline(selectedItem.id);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "حدث خطأ أثناء تنفيذ الإجراء.");
    } finally { setBusy(false); }
  }

  async function selectItem(id: string) {
    setSelected(id); setTimeline(null); setError(""); setMessage("");
    try { await loadTimeline(id); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "تعذر تحميل سجل الطلب."); }
  }

  return (
    <main className="page-shell">
      <header className="topbar">
        <Link className="brand" href="/">أبشر <span>اليمن</span></Link>
        <nav aria-label="التنقل الرئيسي"><Link href="/dashboard">لوحة المستخدم</Link><Link href="/services">الخدمات</Link></nav>
      </header>
      <section className="section page-content organization-workspace" aria-labelledby="workspace-title">
        <p className="eyebrow">بوابة مقدم الخدمة</p>
        <h1 id="workspace-title">إدارة طلبات الجهة</h1>
        <p className="lead">قائمة الطلبات المسندة وصلاحيات المراجعة تعتمد على عضويتك ودورك داخل الجهة.</p>
        <p className="workspace-org">معرّف الجهة: <code>{organizationId}</code></p>
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        {message ? <p className="workspace-success" role="status">{message}</p> : null}
        <div className="workspace-grid">
          <section aria-labelledby="queue-title">
            <div className="section-heading section-heading--compact"><div><p className="eyebrow">صندوق العمل</p><h2 id="queue-title">الطلبات ({items.length})</h2></div><button className="secondary-button" type="button" onClick={() => { setLoading(true); refresh().catch(e => setError(e.message)).finally(() => setLoading(false)); }}>تحديث</button></div>
            {loading ? <p className="attachment-help">جارٍ تحميل الطلبات...</p> : items.length === 0 ? <div className="notice">لا توجد طلبات مسندة متاحة لك حالياً.</div> : (
              <div className="workspace-queue">{items.map(item => (
                <button key={item.id} type="button" className={`workspace-queue-item ${selected === item.id ? "is-selected" : ""}`} onClick={() => void selectItem(item.id)}>
                  <span className="workspace-queue-item__top"><strong>طلب #{item.id.slice(0, 8)}</strong><span className="attachment-status">{statusLabels[item.status] ?? item.status}</span></span>
                  <small>الخدمة: {item.serviceId.slice(0, 8)} · {dateFormat.format(new Date(item.createdAt))}</small>
                  <small>المسند إليه: {item.assignedToUserId.slice(0, 8)}</small>
                </button>
              ))}</div>
            )}
          </section>
          <section className="workspace-detail" aria-labelledby="detail-title">
            <div className="section-heading section-heading--compact"><div><p className="eyebrow">مراجعة ومعالجة</p><h2 id="detail-title">تفاصيل الطلب</h2></div></div>
            {!selectedItem ? <div className="notice">اختر طلباً من القائمة لعرض سجل المتابعة والإجراءات المتاحة.</div> : (
              <>
                <div className="workspace-detail-card">
                  <strong>طلب #{selectedItem.id}</strong>
                  <p>الحالة: {statusLabels[selectedItem.status] ?? selectedItem.status}</p>
                  <p>مقدم الطلب: {selectedItem.userId}</p>
                  <p>تاريخ الإسناد: {dateFormat.format(new Date(selectedItem.assignedAt))}</p>
                  {selectedItem.note ? <p>ملاحظة الإسناد: {selectedItem.note}</p> : null}
                </div>
                <div className="workspace-action-card">
                  <h3>إسناد / إعادة إسناد</h3>
                  <p className="attachment-help">أدخل معرّف عضو الجهة الذي يحمل دور مسؤول الجهة أو موظف الخدمة. هذا الإجراء متاح لمسؤول الجهة فقط.</p>
                  <label htmlFor="staff-assignee">معرّف الموظف</label>
                  <input id="staff-assignee" className="workspace-input" value={assignee} onChange={e => setAssignee(e.target.value)} placeholder="UUID" dir="ltr" />
                  <label htmlFor="assignment-note">ملاحظة (اختيارية)</label>
                  <input id="assignment-note" className="workspace-input" value={assignmentNote} onChange={e => setAssignmentNote(e.target.value)} />
                  <button className="secondary-button" disabled={busy || !assignee.trim()} onClick={() => void submitAction("assign")}>إسناد الطلب</button>
                </div>
                <div className="workspace-action-card">
                  <h3>طلب مستندات إضافية</h3>
                  <p className="attachment-help">سيتم تحويل الطلب إلى حالة انتظار المستخدم وإرسال إشعار له. متاح لمسؤول الجهة أو الموظف المسند إليه الطلب.</p>
                  <label htmlFor="document-request">المستندات أو التوضيحات المطلوبة</label>
                  <textarea id="document-request" className="workspace-input" rows={4} maxLength={1000} value={documentNote} onChange={e => setDocumentNote(e.target.value)} placeholder="يرجى إرفاق..." />
                  <button className="secondary-button" disabled={busy || documentNote.trim().length === 0} onClick={() => void submitAction("request-documents")}>إرسال طلب الاستكمال</button>
                </div>
                <div className="workspace-action-card">
                  <h3>سجل الإجراءات</h3>
                  {!timeline ? <p className="attachment-help">جارٍ تحميل السجل...</p> : <>
                    <p className="attachment-help">آخر إسناد: {dateFormat.format(new Date(timeline.assignment.assignedAt))}</p>
                    <ol className="workspace-timeline">{timeline.events.map(event => <li key={event.id}><strong>{statusLabels[event.toStatus] ?? event.toStatus}</strong><small>{dateFormat.format(new Date(event.occurredAt))}</small>{event.note ? <p>{event.note}</p> : null}</li>)}</ol>
                  </>}
                </div>
              </>
            )}
          </section>
        </div>
      </section>
      <footer><strong>أبشر اليمن</strong><span>منصة خاصة مستقلة، وليست جهة حكومية.</span></footer>
    </main>
  );
}
