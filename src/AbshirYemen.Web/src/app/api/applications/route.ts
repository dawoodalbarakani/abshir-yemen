import { NextRequest, NextResponse } from "next/server";
import { cookies } from "next/headers";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

export async function POST(request: NextRequest) {
  const token = (await cookies()).get("abshir_access")?.value;
  if (!token) return NextResponse.json({ message: "يرجى تسجيل الدخول أولاً." }, { status: 401 });
  const body = await request.json() as { serviceId?: string; answers?: { fullName?: string; phone?: string; notes?: string } };
  if (!body.serviceId || !body.answers?.fullName?.trim()) return NextResponse.json({ message: "يرجى إدخال الاسم واختيار الخدمة." }, { status: 400 });

  const upstream = await fetch(`${apiBaseUrl}/api/v1/applications`, {
    method: "POST",
    headers: { "content-type": "application/json", authorization: `Bearer ${token}` },
    body: JSON.stringify({ serviceId: body.serviceId, payloadJson: JSON.stringify(body.answers) }),
    cache: "no-store",
  });
  const payload = await upstream.json().catch(() => ({}));
  return NextResponse.json(payload, { status: upstream.status });
}
