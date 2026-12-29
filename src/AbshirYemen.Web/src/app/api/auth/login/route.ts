import { NextRequest, NextResponse } from "next/server";

const apiBaseUrl = process.env.ABSHIR_API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

export async function POST(request: NextRequest) {
  const body = await request.json() as { email?: string; password?: string };
  if (!body.email || !body.password) return NextResponse.json({ message: "البريد الإلكتروني وكلمة المرور مطلوبان." }, { status: 400 });

  const upstream = await fetch(`${apiBaseUrl}/api/v1/auth/login`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify({ email: body.email, password: body.password, useCookies: false }),
    cache: "no-store",
  });
  const payload = await upstream.json().catch(() => ({})) as { accessToken?: string; refreshToken?: string; expiresIn?: number; title?: string; detail?: string; message?: string };
  if (!upstream.ok || !payload.accessToken) {
    return NextResponse.json({ message: payload.detail ?? payload.title ?? payload.message ?? "تعذر تسجيل الدخول. تحقق من البيانات وحاول مجدداً." }, { status: upstream.status || 401 });
  }

  const response = NextResponse.json({ authenticated: true });
  const secure = process.env.NODE_ENV === "production";
  response.cookies.set("abshir_access", payload.accessToken, { httpOnly: true, secure, sameSite: "lax", path: "/", maxAge: payload.expiresIn ?? 900 });
  if (payload.refreshToken) response.cookies.set("abshir_refresh", payload.refreshToken, { httpOnly: true, secure, sameSite: "lax", path: "/", maxAge: 60 * 60 * 24 * 14 });
  return response;
}
