import { cookies } from "next/headers";
import { NextRequest, NextResponse } from "next/server";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

type RouteContext = { params: Promise<{ applicationId: string; attachmentId: string }> };

export async function GET(_request: NextRequest, context: RouteContext) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const { applicationId, attachmentId } = await context.params;
  const upstream = await fetch(
    `${apiBaseUrl}/api/v1/applications/${encodeURIComponent(applicationId)}/attachments/${encodeURIComponent(attachmentId)}/content`,
    { headers: { authorization: `Bearer ${token}` }, cache: "no-store" },
  );
  if (!upstream.ok) {
    const payload = await upstream.json().catch(() => ({ message: "تعذر تحميل الملف." }));
    return NextResponse.json(payload, { status: upstream.status });
  }
  const headers = new Headers();
  headers.set("content-type", upstream.headers.get("content-type") ?? "application/octet-stream");
  const disposition = upstream.headers.get("content-disposition");
  if (disposition) headers.set("content-disposition", disposition);
  headers.set("cache-control", "private, no-store");
  return new NextResponse(upstream.body, { status: 200, headers });
}
