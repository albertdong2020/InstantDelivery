// 调 API：地址加 /api/ 前缀，收发 JSON。失败抛出 ApiError；正文为空时返回 null。

export class ApiError extends Error {
  readonly status: number;
  readonly body: string;

  constructor(status: number, body: string) {
    super(`API ${status}`);
    this.name = 'ApiError';
    this.status = status;
    this.body = body;
  }
}

export type Method = 'GET' | 'POST' | 'PUT' | 'DELETE';

/** path 不带前导斜杠，可以带查询串，例如 `Packages/Cost?Weight=5` */
export async function api<T>(method: Method, path: string, body?: unknown): Promise<T | null> {
  const hasBody = body !== undefined;
  const response = await fetch(`/api/${path}`, {
    method,
    headers: hasBody ? { 'Content-Type': 'application/json' } : undefined,
    body: hasBody ? JSON.stringify(body) : undefined,
  });
  const text = await response.text();
  if (!response.ok) {
    throw new ApiError(response.status, text);
  }
  return text === '' ? null : (JSON.parse(text) as T);
}
