import { HttpInterceptorFn } from '@angular/common/http';

/** Mirrors `CsrfHeaderMiddleware` of the gateway: every unsafe request must carry it. */
export const CSRF_HEADER = 'X-CSRF';
export const CSRF_HEADER_VALUE = '1';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS', 'TRACE']);

export const csrfInterceptor: HttpInterceptorFn = (request, next) => {
  if (SAFE_METHODS.has(request.method.toUpperCase())) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { [CSRF_HEADER]: CSRF_HEADER_VALUE } }));
};
