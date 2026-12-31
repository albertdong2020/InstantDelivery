import { pl } from '../text/pl';

// 门户在下一批做，这里只是占位
export function PortalPage() {
  return (
    <section className="container py-4">
      <h2>{pl.portalTitle}</h2>
      <p>{pl.portalSoon}</p>
    </section>
  );
}
