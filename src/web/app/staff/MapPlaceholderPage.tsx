// 地图：还没做。以后再接地图服务，这里只放一段说明。
import { pl } from '../text/pl';

export function MapPlaceholderPage() {
  return (
    <section>
      <h4 className="mb-3">{pl.menuMap}</h4>
      <p data-testid="map-placeholder">{pl.mapLater}</p>
    </section>
  );
}
