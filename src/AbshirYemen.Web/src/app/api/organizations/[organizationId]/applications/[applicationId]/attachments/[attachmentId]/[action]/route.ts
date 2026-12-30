import { cookies } from "next/headers";
import { NextRequest, NextResponse } from "next/server";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";
type Context = { params: Promise<{ organizationId: string; applicationId: string; attachmentId: string; action: string }> };

export async function GET(_request: NextRequest, context: Context) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const { organizationId, applicationId, attachmentId, action } = await context.params;
  if (action !== "content") return NextResponse.json({ message: "المسار غير متاح." }, { status: 404 });
  const response = await fetch(`${apiBaseUrl}/api/v1/organizations/${encodeURIComponent(organizationId)}/applications/${encodeURIComponent(applicationId)}/attachments/${encodeURIComponent(attachmentId)}/content`, {
    headers: { authorization: `Bearer ${token}` }, cache: "no-store",
  });
  if (!response.ok) {
    const payload = await response.json().catch(() => ({ message: "تعذر تنزيل الملف." }));
    return NextResponse.json(payload, { status: response.status });
  }
  const headers = new Headers();
  const contentType = response.headers.get("content-type");
  const disposition = response.headers.get("content-disposition");
  if (contentType) headers.set("content-type", contentType);
  if (disposition) headers.set("content-disposition", disposition);
  headers.set("cache-control", "private, no-store");
  headers.set("x-content-type-options", "nosniff");
  return new NextResponse(response.body, { status: response.status, headers });
}

export async function POST(request: NextRequest, context: Context) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const { organizationId, applicationId, attachmentId, action } = await context.params;
  if (action !== "review") return NextResponse.json({ message: "المسار غير متاح." }, { status: 404 });
  const body = await request.json().catch(() => ({}));
  const response = await fetch(`${apiBaseUrl}/api/v1/organizations/${encodeURIComponent(organizationId)}/applications/${encodeURIComponent(applicationId)}/attachments/${encodeURIComponent(attachmentId)}/review`, {
    method: "POST",
    headers: { authorization: `Bearer ${token}`, "content-type": "application/json" },
    body: JSON.stringify(body), cache: "no-store",
  });
  const payload = await response.json().catch(() => ({}));
  return NextResponse.json(payload, { status: response.status });
}
