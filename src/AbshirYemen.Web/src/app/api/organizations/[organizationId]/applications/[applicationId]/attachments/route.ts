import { cookies } from "next/headers";
import { NextResponse } from "next/server";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";
type Context = { params: Promise<{ organizationId: string; applicationId: string }> };

export async function GET(_request: Request, context: Context) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const { organizationId, applicationId } = await context.params;
  const response = await fetch(`${apiBaseUrl}/api/v1/organizations/${encodeURIComponent(organizationId)}/applications/${encodeURIComponent(applicationId)}/attachments`, {
    headers: { authorization: `Bearer ${token}` }, cache: "no-store",
  });
  const payload = await response.json().catch(() => []);
  return NextResponse.json(payload, { status: response.status });
}
