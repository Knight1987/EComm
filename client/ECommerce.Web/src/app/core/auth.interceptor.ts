import { HttpInterceptorFn } from '@angular/common/http';

const TokenKey = 'ecommerce_jwt';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = localStorage.getItem(TokenKey);
  if (!token) return next(req);
  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

export { TokenKey };
