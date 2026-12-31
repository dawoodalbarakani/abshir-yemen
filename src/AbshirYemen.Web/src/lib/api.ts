export type ServiceDeliveryType = "Platform" | "Partner" | "GuidanceOnly";

export interface ServiceSummary {
  id: string;
  slug: string;
  nameAr: string;
  nameEn: string;
  descriptionAr: string;
  deliveryType: ServiceDeliveryType;
  providerName: string;
}

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5000";

export async function getServices(): Promise<ServiceSummary[]> {
  const response = await fetch(`${apiBaseUrl}/api/v1/services`, {
    next: { revalidate: 60 },
  });
  if (!response.ok) throw new Error("تعذر تحميل دليل الخدمات حالياً.");
  return response.json() as Promise<ServiceSummary[]>;
}
