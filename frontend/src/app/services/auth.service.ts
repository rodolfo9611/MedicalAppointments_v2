import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';

/** Perfiles internos usados por la interfaz. */
export type RolUsuario = 'admin' | 'medico' | 'recepcionista';

export interface SesionDemo {
  token: string;
  usuario: string;
  nombre: string;
  rol: RolUsuario;
  roles: RolUsuario[];
  medicoId: number | null;
  expira: number;
}

interface RespuestaLogin {
  token: string;
  usuario: string;
  nombre: string;
  rol: string;
  roles?: string[];
  medicoId?: number | null;
  expira: number;
}

interface ClaimsToken {
  sub?: string;
  unique_name?: string;
  nombre?: string;
  name?: string;
  role?: string | string[];
  roles?: string | string[];
  medicoId?: number | string;
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'?: string | string[];
  exp?: number;
}

const CLAIM_ROL = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

/**
 * Autenticación real contra el microservicio de Citas.
 * El perfil y el médico se leen del JWT firmado, nunca de un archivo ni de un control local.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly claveToken = 'medicare.hub.token';

  constructor(private readonly http: HttpClient) {}

  async login(usuario: string, contrasena: string): Promise<SesionDemo> {
    try {
      const respuesta = await firstValueFrom(
        this.http.post<RespuestaLogin>(`${environment.api.auth}/auth/login`, {
          usuario,
          contrasena
        })
      );

      const claims = this.decodificar(respuesta.token);
      const roles = this.normalizarRoles(
        claims.roles,
        claims.role,
        claims[CLAIM_ROL],
        respuesta.roles
      );
      if (roles.length === 0) throw new Error('El token recibido no contiene un perfil válido.');

      const sesion: SesionDemo = {
        token: respuesta.token,
        usuario: claims.sub ?? claims.unique_name ?? respuesta.usuario,
        nombre: claims.nombre ?? claims.name ?? respuesta.nombre,
        rol: this.rolPrincipal(roles),
        roles,
        medicoId: this.normalizarMedicoId(claims.medicoId ?? respuesta.medicoId),
        expira: claims.exp ? claims.exp * 1000 : respuesta.expira
      };

      localStorage.setItem(this.claveToken, sesion.token);
      return sesion;
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        throw new Error(error.error?.message || 'El usuario no existe o la contraseña es incorrecta.');
      }
      if (error instanceof HttpErrorResponse && error.status === 0) {
        throw new Error('No fue posible conectar con el servidor de autenticación.');
      }
      throw error;
    }
  }

  /** Reconstruye la sesión desde el JWT guardado; los roles no se persisten por separado. */
  async leerSesion(): Promise<SesionDemo | null> {
    const token = localStorage.getItem(this.claveToken);
    if (!token) return null;

    try {
      const claims = this.decodificar(token);
      const roles = this.normalizarRoles(
        claims.roles,
        claims.role,
        claims[CLAIM_ROL]
      );
      const expira = claims.exp ? claims.exp * 1000 : 0;

      if (roles.length === 0 || !expira || expira <= Date.now()) {
        this.cerrarSesion();
        return null;
      }

      return {
        token,
        usuario: claims.sub ?? claims.unique_name ?? '',
        nombre: claims.nombre ?? claims.name ?? claims.sub ?? '',
        rol: this.rolPrincipal(roles),
        roles,
        medicoId: this.normalizarMedicoId(claims.medicoId),
        expira
      };
    } catch {
      this.cerrarSesion();
      return null;
    }
  }

  token(): string | null {
    return localStorage.getItem(this.claveToken);
  }

  cerrarSesion(): void {
    localStorage.removeItem(this.claveToken);
  }

  /** El backend emite `roles` como "Admin,Medico" y además un ClaimTypes.Role
   *  por rol. Se aceptan ambos formatos para no perder perfiles múltiples. */
  private normalizarRoles(...fuentes: Array<string | string[] | null | undefined>): RolUsuario[] {
    const valores: string[] = [];

    for (const fuente of fuentes) {
      if (Array.isArray(fuente)) {
        valores.push(...fuente.filter((item): item is string => typeof item === 'string'));
      } else if (typeof fuente === 'string') {
        valores.push(...fuente.split(','));
      }
    }

    const validos: RolUsuario[] = ['admin', 'medico', 'recepcionista'];
    return validos.filter((rol) =>
      valores.some((item) => item.trim().toLowerCase() === rol)
    );
  }

  private rolPrincipal(roles: RolUsuario[]): RolUsuario {
    return roles[0];
  }

  private normalizarMedicoId(valor: number | string | null | undefined): number | null {
    if (typeof valor === 'number' && valor > 0) return valor;
    const id = Number(valor);
    return Number.isFinite(id) && id > 0 ? id : null;
  }

  private decodificar(token: string): ClaimsToken {
    const parte = token.split('.')[1];
    if (!parte) throw new Error('Token JWT inválido.');

    const base64 = parte.replace(/-/g, '+').replace(/_/g, '/');
    const relleno = base64.length % 4 === 0 ? '' : '='.repeat(4 - (base64.length % 4));
    return JSON.parse(decodeURIComponent(escape(atob(base64 + relleno)))) as ClaimsToken;
  }
}
