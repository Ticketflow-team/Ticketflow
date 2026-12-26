type QrArtProps = {
  seed: string;
  className?: string;
  label?: string;
};

function hash(seed: string, x: number, y: number): number {
  let value = 2166136261;
  const input = `${seed}:${x}:${y}`;
  for (let index = 0; index < input.length; index += 1) {
    value ^= input.charCodeAt(index);
    value = Math.imul(value, 16777619);
  }
  return (value >>> 0) % 100;
}

function finderOn(x: number, y: number, originX: number, originY: number): boolean {
  const dx = x - originX;
  const dy = y - originY;
  if (dx < 0 || dx > 6 || dy < 0 || dy > 6) return false;
  const border = dx === 0 || dx === 6 || dy === 0 || dy === 6;
  const center = dx >= 2 && dx <= 4 && dy >= 2 && dy <= 4;
  return border || center;
}

function inFinderZone(x: number, y: number): boolean {
  const topLeft = x < 8 && y < 8;
  const topRight = x > 12 && y < 8;
  const bottomLeft = x < 8 && y > 12;
  return topLeft || topRight || bottomLeft;
}

function isFilled(x: number, y: number, seed: string): boolean {
  if (finderOn(x, y, 0, 0) || finderOn(x, y, 14, 0) || finderOn(x, y, 0, 14)) return true;
  if (inFinderZone(x, y)) return false;
  const timing = x === 6 || y === 6;
  if (timing) return (x + y) % 2 === 0;
  return hash(seed, x, y) < 46;
}

export function QrArt({ seed, className, label = 'Entry QR code' }: QrArtProps) {
  const cells: { x: number; y: number }[] = [];
  for (let y = 0; y < 21; y += 1) {
    for (let x = 0; x < 21; x += 1) {
      if (isFilled(x, y, seed)) cells.push({ x, y });
    }
  }

  return (
    <svg
      className={className}
      viewBox="0 0 21 21"
      role="img"
      aria-label={label}
      shapeRendering="crispEdges"
    >
      <rect width="21" height="21" fill="#ffffff" />
      {cells.map((cell) => (
        <rect key={`${cell.x}-${cell.y}`} x={cell.x} y={cell.y} width="1" height="1" fill="#071225" />
      ))}
    </svg>
  );
}
