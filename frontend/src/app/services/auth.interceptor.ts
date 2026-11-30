import { HttpInterceptorFn } from '@angular/common/http';

/** Adjunta el JWT a todas las llamadas a los microservicios. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = localStorage.getItem('medicare.hub.token');

  if (token && !request.url.endsWith('/auth/login')) {
    request = request.clone({
      setHeaders: { Authorization: `Bearer ${token}` }
    });
  }

  return next(request);
};
