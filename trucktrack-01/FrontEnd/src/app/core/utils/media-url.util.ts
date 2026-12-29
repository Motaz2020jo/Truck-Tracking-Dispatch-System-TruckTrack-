import { environment } from '../../../environments/environment';

export function resolveBackendAssetUrl(path?: string | null): string | null {
  if (!path?.trim()) {
    return null;
  }

  const trimmed = path.trim();
  if (trimmed.startsWith('http://') || trimmed.startsWith('https://')) {
    return trimmed;
  }

  const backendOrigin = environment.apiUrl.replace(/\/api\/?$/, '');
  const normalizedPath = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
  return `${backendOrigin}${normalizedPath}`;
}
