import { cookies } from "next/headers";
import { NextRequest, NextResponse } from "next/server";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";
type Context = { params: Promise<{ organizationId: string; applicationId: string; action: string }> };

async function proxy(request: NextRequest, context: Context, method: "GET" | "POST") {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const { organizationId, applicationId, action } = await context.params;
  if (!["assign", "request-documents", "timeline"].includes(action)) return NextResponse.json({ message: "المسار غير متاح." }, { status: 404 });
  if ((action === "timeline") !== (method === "GET")) return NextResponse.json({ message: "الطريقة غير مدعومة." }, { status: 405 });
  const body = method === "POST" ? await request.json().catch(() => ({})) : undefined;
  const response = await fetch(`${apiBaseUrl}/api/v1/organizations/${encodeURIComponent(organizationId)}/applications/${encodeURIComponent(applicationId)}/${action}`, {
    method, headers: { authorization: `Bearer ${token}`, ...(method === "POST" ? { "content-type": "application/json" } : {}) },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }), cache: "no-store",
  });
  const payload = await response.json().catch(() => ({}));
  return NextResponse.json(payload, { status: response.status });
}
export async function GET(request: NextRequest, context: Context) { return proxy(request, context, "GET"); }
export async function POST(request: NextRequest, context: Context) { return proxy(request, context, "POST"); }
