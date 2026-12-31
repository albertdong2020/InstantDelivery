import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router';
import { TextField } from '../shared/TextField';
import { matches, required, validate, type Errors } from '../shared/form';
import { pl } from '../text/pl';
import { Carousel, type Slide } from './Carousel';

const slides: Slide[] = [
  { image: '/images/img3.jpg', caption: pl.slide1 },
  {
    image: '/images/img2.jpg',
    caption: <>{pl.slide2Prefix}<Link to="/about">{pl.slide2Link}</Link></>,
  },
  { image: '/images/img1.jpg', caption: pl.slide3 },
];

const trackRules = {
  packageId: [required(pl.required), matches(/^\d+$/, pl.badPackageId)],
};

export function HomePage() {
  const navigate = useNavigate();
  const [packageId, setPackageId] = useState('');
  const [errors, setErrors] = useState<Errors>({});

  function submitTrack(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = packageId.trim();
    const found = validate({ packageId: value }, trackRules);
    setErrors(found);
    if (Object.keys(found).length === 0) {
      navigate(`/track/${value}`);
    }
  }

  return (
    <>
      <Carousel slides={slides} />

      <section className="container py-4">
        <div className="row">
          <div className="col-lg-4 col-md-4">
            <h3>{pl.trackTitle}</h3>
            <p>{pl.trackText}</p>
            <form onSubmit={submitTrack} noValidate>
              <TextField
                name="packageId"
                label={pl.trackLabel}
                type="search"
                inputMode="numeric"
                placeholder={pl.trackPlaceholder}
                value={packageId}
                onChange={setPackageId}
                error={errors.packageId}
              />
              <button type="submit" className="btn btn-info" data-testid="track-submit">{pl.trackSubmit}</button>
            </form>
          </div>
          <div className="col-lg-4 col-md-4">
            <h3>{pl.costTitle}</h3>
            <p>{pl.costText}</p>
            <Link to="/cost" className="btn btn-primary" data-testid="link-cost">{pl.costLink}</Link>
          </div>
          <div className="col-lg-4 col-md-4">
            <h3>{pl.accountTitle}</h3>
            <p>{pl.accountText}</p>
            <Link to="/portal" className="btn btn-primary">{pl.portalLink}</Link>
          </div>
        </div>
      </section>

      <section className="section-colored py-4">
        <div className="container">
          <div className="row align-items-center">
            <div className="col-lg-6 col-md-6">
              <ul className="list-unstyled">
                {pl.sellingPoints.map((point) => <li key={point}>{point}</li>)}
              </ul>
            </div>
            <div className="col-md-5">
              <img className="img-fluid" src="/images/img4.jpg" alt="" />
            </div>
          </div>
        </div>
      </section>
    </>
  );
}
