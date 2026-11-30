# Ejecución local (SQL Server) — Docker queda en pausa

> Este archivo conserva su nombre histórico, pero **el flujo vigente no usa Docker**.
> Los artefactos (`docker-compose.yml`, `docker/aspnet.Dockerfile`, `frontend/Dockerfile`,
> `frontend/nginx.conf`) se dejan en el repositorio como referencia futura, sin ejecutarlos.

La diferencia respecto al esquema anterior es únicamente la persistencia:

- Los datos ya no se guardan en `localStorage` ni en `usuarios.json`; se guardan en **SQL Server local (`CitasDB`)**.
- El login ya no valida contra un archivo: `POST /api/auth/login` consulta `seguridad.Usuarios` en la BD.
- `DemoUsers` en `appsettings.json` solo siembra/actualiza esa tabla al arrancar; en ejecución la fuente de verdad es la BD.
- Como es una demo y no un proyecto en producción, **la contraseña es `123` para los cuatro usuarios**. El hash PBKDF2 se guarda en la columna `ContrasenaHash`; el texto `123` no está escrito en el frontend.

## Cómo se levanta como antes

1. SQL Server local ya existente (`DESKTOP-B9GUC6S\\SQLEXPRESS02`, base `CitasDB`), según
   `ConnectionStrings:CitasDB` en `src/MedicalAppointments.Api/appsettings.json`.
2. APIs con Visual Studio (varios proyectos de inicio) o con `dotnet run`:

   | Proyecto | URL |
   | --- | --- |
   | `src/MedicalAppointments.Api` (Citas + Auth + disponibilidad) | http://localhost:5000 |
   | `MicroservicioPacientes.Api` | http://localhost:5015 |
   | `src/Notifications/MedicalAppointments.Notifications.Api` | http://localhost:5100 |
   | `src/Notifications/MedicalAppointments.Notifications.Worker` | — (servicio en segundo plano) |
   | `src/RecetasMedicas/MedicalAppointments.RecetasMedicas.Api` | http://localhost:5200 |
   | `src/Reportes/MedicalAppointments.Reportes.Api` | http://localhost:5300 |

3. Frontend: `cd frontend && npm start` → http://localhost:4200. CORS solo permite ese origen.

## Credenciales de demostración (guardadas en la BD)

| Usuario | Contraseña | Perfil |
| --- | --- | --- |
| `admin` | `123` | Admin superusuario: Dashboard, Reportes, Modo desarrollador, agenda completa y acciones de Doctor |
| `rodolfo` | `123` | Admin superusuario: lo mismo que `admin` |
| `medico` | `123` | Doctor: Mis métricas, solo sus citas, historial y recetas (sin Dashboard ni Reportes) |
| `adelio` | `123` | Doctor (`MedicoID = 8`): lo mismo que `medico` |
| `recepcionista` | `123` | Recepción: agenda completa, sin diagnósticos ni recetas (solo imprimir) |
| `lorena` | `123` | Recepción: lo mismo que `recepcionista` |

El perfil que ve el frontend se lee del JWT devuelto por el servidor; el desplegable `Perfil` del login solo precarga los nombres, no decide el rol.

## Si la BD viene del esquema anterior

Si `CitasDB` todavía tiene las tablas viejas en `dbo` (`dbo.Citas`, `dbo.Estados_Cita`, ...), bórrala **una sola vez** desde SSMS antes de levantar las APIs:

```sql
DROP DATABASE CitasDB;
```

Al arrancar, cada servicio crea únicamente su esquema (`seguridad`, `catalogos`, `citas`, `pacientes`, `notificaciones`, `recetas`). El inicializador no renombra tablas antiguas.

## Para la presentación (sin terminales abiertas)

Los servicios se pueden dejar corriendo en segundo plano con:

```powershell
.\scripts\start-local.ps1
```

Ese script compila, levanta frontend + 5 APIs + Worker como procesos ocultos, espera a que
`4200` y `5000` estén escuchando y guarda los PID en `logs\pid.local.json`. Los errores
quedan en `logs\*.err.log`. Para detener todo:

```powershell
.\scripts\stop-local.ps1
```

Si aparece “No fue posible cargar el resumen ejecutivo”, revisa `logs\Reportes.err.log`
y vuelve a cargar la página: el dashboard ahora reintenta automáticamente mientras el
servicio de Reportes termina de arrancar.

## Aviso de seguridad (repositorio público)

Este repositorio es público. **Todas las credenciales que aparecen en él son de demostración** y no deben usarse en un despliegue real:

- La clave JWT `MediCareHub_Demo_Clave_2026_Segura_1234567890`, el issuer `MediCareHub` y el audience `MediCareHub.Client` están escritos en los `appsettings.json` y en `docker-compose.yml` para que la demo funcione sin configuración previa.
- En `docker-compose.yml` la contraseña de SQL Server tiene el valor por defecto `Clinica2026!Segura` (variable `MSSQL_SA_PASSWORD`). Docker está en pausa: el flujo vigente usa SQL Server local con `Trusted_Connection=True`.
- Las contraseñas de los seis usuarios demo son `123`; se guardan como hash PBKDF2, nunca en texto plano (ver tabla más arriba).
- Los archivos `database/*.sql` contienen el esquema y datos de ejemplo; no contienen información clínica real.

Si el sistema llega a desplegarse, hay que **reemplazar la clave JWT y la contraseña de SQL por variables de entorno o un gestor de secretos** antes de publicarlo. Cambiar la clave JWT invalida los tokens emitidos, por lo que hay que volver a iniciar sesión.

## Documentación adicional

- `DATABASE_DESIGN.md`: auditoría del esquema anterior, diseño por esquemas ya implementado y guion para la presentación.
- `database/EsquemaCoherente.sql`: DDL objetivo generado desde los modelos EF (6 esquemas, 13 tablas, 10 FK, índices y catálogos).
