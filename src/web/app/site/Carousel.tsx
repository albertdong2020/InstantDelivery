import { useEffect, useState, type ReactNode } from 'react';
import { pl } from '../text/pl';

export interface Slide {
  image: string;
  caption: ReactNode;
}

const INTERVAL_MS = 15000;

// 自己写的轮播：左右按钮手动换，停 15 秒自动换；手动换以后重新计时。不用 Bootstrap 的 JavaScript。
export function Carousel({ slides }: { slides: Slide[] }) {
  const [index, setIndex] = useState(0);
  const count = slides.length;

  useEffect(() => {
    const timer = setTimeout(() => setIndex((current) => (current + 1) % count), INTERVAL_MS);
    return () => clearTimeout(timer);
  }, [index, count]);

  const move = (step: number) => setIndex((current) => (current + step + count) % count);

  return (
    <div className="carousel-box">
      {slides.map((slide, i) => (
        <div key={slide.image} className={i === index ? 'carousel-slide active' : 'carousel-slide'}>
          <img src={slide.image} alt="" />
          <div className="carousel-caption">
            <h1>{slide.caption}</h1>
          </div>
        </div>
      ))}
      <button type="button" className="carousel-control prev" onClick={() => move(-1)} aria-label={pl.prevSlide}>
        {pl.arrowPrev}
      </button>
      <button type="button" className="carousel-control next" onClick={() => move(1)} aria-label={pl.nextSlide}>
        {pl.arrowNext}
      </button>
    </div>
  );
}
