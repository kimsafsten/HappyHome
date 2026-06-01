import { api } from './client';

export const tidsluckaApi = {
  ledigaDagar: (terapeutId) =>
    api
      .get(`/Tidslucka/lediga-dagar/${terapeutId}`)
      .then((r) => r.data),
  lediga: (terapeutId, datumISO) =>
    api
      .get(`/Tidslucka/lediga`, { params: { terapeutId, datum: datumISO } })
      .then((r) => r.data),
  skapa: ({ terapeutId, start, slut }) =>
    api
      .post('/Tidslucka', { terapeutId, start, slut })
      .then((r) => r.data),
  taBort: (id) => api.delete(`/Tidslucka/${id}`),
};
