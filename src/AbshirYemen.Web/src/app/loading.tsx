export default function Loading() {
  return (
    <main className="page-shell" aria-busy="true" aria-live="polite">
      <header className="topbar"><span className="brand">أبشر <span>اليمن</span></span><span className="loading-label">جارٍ التحميل</span></header>
      <section className="section page-content">
        <div className="skeleton skeleton--eyebrow" />
        <div className="skeleton skeleton--title" />
        <div className="skeleton skeleton--copy" />
        <div className="skeleton-grid">
          <div className="skeleton skeleton--card" />
          <div className="skeleton skeleton--card" />
          <div className="skeleton skeleton--card" />
        </div>
      </section>
    </main>
  );
}
