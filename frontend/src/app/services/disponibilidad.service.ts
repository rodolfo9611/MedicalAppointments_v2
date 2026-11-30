import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export type MotivoHorario = 'ok' | 'pasado' | 'fuera' | 'ocupado' | 'sin-datos';

export interface ValidacionHorario {
  valido: boolean;
  mensaje: string;
  motivo: MotivoHorario;
}

export interface SlotHorario {
  hora: string;
  disponible: boolean;
  seleccionado: boolean;
}

interface SlotsResponse {
  slots: Array<{ hora: string; disponible: boolean }>;
}

/**
 * Cliente de la disponibilidad calculada en el backend.
 * No existen reservas locales: la validación definitiva ocurre al crear o reprogramar.
 */
@Injectable({ providedIn: 'root' })
export class DisponibilidadService {
  constructor(private readonly http: HttpClient) {}

  obtenerSlots(medicoID: number, fecha: string): Observable<SlotHorario[]> {
    return this.http
      .get<SlotsResponse>(`${environment.api.citas}/citas/disponibilidad`, {
        params: { medicoID, fecha }
      })
      .pipe(map((respuesta) => (respuesta.slots ?? []).map((slot) => ({ ...slot, seleccionado: false }))));
  }

  validar(medicoID: number, fecha: string, hora: string): Observable<ValidacionHorario> {
    return this.http.post<ValidacionHorario>(`${environment.api.citas}/citas/validar-horario`, {
      medicoID,
      fechaHoraInicio: `${fecha}T${hora}:00`
    });
  }
}
