import { useEffect, useState } from 'react';
import { useParams } from 'react-router';
import { api, ApiError } from '../shared/api';
import { MessageError } from '../shared/Message';
import { pl } from '../text/pl';

interface PackageEvent {
  date: string;
  eventType: string;
}

type Status = 'loading' | 'ready' | 'notFound' | 'failed';

const dateFormat: Intl.DateTimeFormatOptions = {
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
};

export function TrackPage() {
  const { id = '' } = useParams();
  const [events, setEvents] = useState<PackageEvent[]>([]);
  const [status, setStatus] = useState<Status>('loading');

  useEffect(() => {
    // 换了单号以后，晚到的旧回答不能盖掉新的
    let current = true;
    setStatus('loading');
    setEvents([]);
    api<PackageEvent[]>('GET', `Packages/${encodeURIComponent(id)}/History`)
      .then((answer) => {
        if (current) {
          setEvents(answer ?? []);
          setStatus('ready');
        }
      })
      .catch((error: unknown) => {
        if (current) {
          setStatus(error instanceof ApiError && error.status === 404 ? 'notFound' : 'failed');
        }
      });
    return () => {
      current = false;
    };
  }, [id]);

  return (
    <section className="container py-4">
      <h2>{pl.trackPageTitle(id)}</h2>
      {status === 'loading' && <p>{pl.loading}</p>}
      {status === 'notFound' && <MessageError text={pl.trackNotFound} />}
      {status === 'failed' && <MessageError text={pl.loadFailed} />}
      {status === 'ready' && (
        <div className="table-responsive">
          <table className="table table-striped">
            <thead>
              <tr>
                <th>{pl.colDate}</th>
                <th>{pl.colEvent}</th>
              </tr>
            </thead>
            <tbody>
              {events.map((event, index) => (
                <tr key={index} data-testid="row" data-id={index}>
                  <td data-testid="cell-date">
                    {new Date(event.date).toLocaleString('pl-PL', dateFormat)}
                  </td>
                  <td data-testid="cell-eventType">{pl.eventTypes[event.eventType] ?? event.eventType}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
