import OrganizationWorkspace from "@/components/organizations/OrganizationWorkspace";
type PageProps = { params: Promise<{ organizationId: string }> };
export default async function OrganizationWorkspacePage({ params }: PageProps) {
  const { organizationId } = await params;
  return <OrganizationWorkspace organizationId={organizationId} />;
}
