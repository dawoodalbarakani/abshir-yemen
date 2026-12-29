import { NextResponse } from "next/server";

export async function POST() {
  const response = NextResponse.json({ loggedOut: true });
  response.cookies.set("abshir_access", "", { httpOnly: true, sameSite: "lax", path: "/", maxAge: 0 });
  response.cookies.set("abshir_refresh", "", { httpOnly: true, sameSite: "lax", path: "/", maxAge: 0 });
  return response;
}
