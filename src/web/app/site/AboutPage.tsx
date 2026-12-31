import { pl } from '../text/pl';

export function AboutPage() {
  return (
    <section className="container py-4">
      <h2>{pl.aboutTitle}</h2>
      <p>{pl.aboutText}</p>
    </section>
  );
}
