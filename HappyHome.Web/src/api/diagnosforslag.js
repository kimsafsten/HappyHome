import { api } from './client';

export const hämtaDiagnosforslag = (konsultationId) =>
  api
    .get(`/konsultationer/${konsultationId}/diagnosforslag`)
    .then((r) => r.data);

export const genereraDiagnosforslag = (konsultationId) =>
  api
    .post(`/konsultationer/${konsultationId}/diagnosforslag`)
    .then((r) => r.data);
