import { cookies } from "next/headers";
import { NextRequest, NextResponse } from "next/server";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

type RouteContext = { params: Promise<{ applicationId: string }> };

export async function GET(_request: NextRequest, context: RouteContext) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const { applicationId } = await context.params;
  const upstream = await fetch(`${apiBaseUrl}/api/v1/applications/${encodeURIComponent(applicationId)}/attachments`, {
    headers: { authorization: `Bearer ${token}` }, cache: "no-store",
  });
  const payload = await upstream.json().catch(() => []);
  return NextResponse.json(payload, { status: upstream.status });
}

export async function POST(request: NextRequest, context: RouteContext) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const formData = await request.formData();
  if (!(formData.get("file") instanceof File)) {
    return NextResponse.json({ message: "يرجى اختيار ملف صالح." }, { status: 400 });
  }
  const { applicationId } = await context.params;
  const upstream = await fetch(`${apiBaseUrl}/api/v1/applications/${encodeURIComponent(applicationId)}/attachments`, {
    method: "POST",
    headers: { authorization: `Bearer ${token}` },
    body: formData,
    cache: "no-store",
  });
  const payload = await upstream.json().catch(() => ({ message: "تعذر رفع الملف." }));
  return NextResponse.json(payload, { status: upstream.status });
}
