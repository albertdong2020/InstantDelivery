// 调 API：地址加 /api/ 前缀。正文是 URLSearchParams 时按表单发（登录），其他按 JSON 收发。
// 失败抛出 ApiError；正文为空时返回 null。任何请求得到 401，先通知登录状态（见 shared/Session.tsx）。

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

let onUnauthorized: (() => void) | null = null;

/** 登录状态注册处理函数：401 时当作登录过期 */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  onUnauthorized = handler;
}

/** path 不带前导斜杠，可以带查询串，例如 `Packages/Cost?Weight=5` */
export async function api<T>(method: Method, path: string, body?: unknown): Promise<T | null> {
  const payload: BodyInit | undefined = body instanceof URLSearchParams
    ? body
    : body === undefined ? undefined : JSON.stringify(body);
  const response = await fetch(`/api/${path}`, {
    method,
    headers: body === undefined || body instanceof URLSearchParams ? undefined : { 'Content-Type': 'application/json' },
    body: payload,
  });
  const text = await response.text();
  if (!response.ok) {
    if (response.status === 401) {
      onUnauthorized?.();
    }
    throw new ApiError(response.status, text);
  }
  return text === '' ? null : (JSON.parse(text) as T);
}

/** API 失败时正文里的 message（老代码的格式）；没有就是 null */
export function messageOf(error: unknown): string | null {
  if (!(error instanceof ApiError)) {
    return null;
  }
  try {
    const { message } = JSON.parse(error.body) as { message?: unknown };
    return typeof message === 'string' ? message : null;
  } catch {
    return null;
  }
}
