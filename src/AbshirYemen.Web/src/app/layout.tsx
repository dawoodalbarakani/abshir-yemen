import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "أبشر اليمن | خدماتك الرقمية",
  description: "منصة خدمات رقمية خاصة ومستقلة في اليمن.",
};

export default function RootLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  return (
    <html lang="ar" dir="rtl">
      <body>{children}</body>
    </html>
  );
}
