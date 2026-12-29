import { HttpErrorResponse } from '@angular/common/http';

export function extractApiErrorMessage(err: HttpErrorResponse, fallbackMessage: string): string {
  if (err.status === 0) {
    return 'Unable to connect to the server. Please check your connection and try again.';
  }

  const body = err.error;

  if (typeof body === 'string' && body.trim()) {
    return body.trim();
  }

  // Check field-level validation errors before the generic ProblemDetails detail message
  if (Array.isArray(body?.errors) && body.errors.length > 0) {
    const messages = body.errors
      .map((e: { error?: string; message?: string }) => e?.error ?? e?.message)
      .filter((msg: unknown): msg is string => typeof msg === 'string' && msg.trim().length > 0);

    if (messages.length > 0) {
      return messages.join(' | ');
    }
  }

  if (body?.errors && typeof body.errors === 'object' && !Array.isArray(body.errors)) {
    const messages = Object.values(body.errors)
      .flat()
      .filter((msg: unknown): msg is string => typeof msg === 'string' && msg.trim().length > 0);

    if (messages.length > 0) {
      return messages.join(' | ');
    }
  }

  if (typeof body?.detail === 'string' && body.detail.trim()) {
    return body.detail.trim();
  }

  if (typeof body?.message === 'string' && body.message.trim()) {
    return body.message.trim();
  }

  if (err.status >= 500) {
    return 'A server error occurred. Please try again later.';
  }

  return fallbackMessage;
}
