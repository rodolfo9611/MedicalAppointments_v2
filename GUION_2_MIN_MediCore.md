# GUION DE 2 MINUTOS — MediCore (para practicar frente al jurado)

**Regla:** hablar sin tecnicismos. No decir JWT, microservicios, PBKDF2, Angular ni .NET. Los números salen de `BusinessCase_MediCare_UPES.md`, que ya está en el repositorio.

**MediCore en una frase:** Es el sistema que ordena toda la clínica: agenda, pacientes, recetas, avisos y reportes en un solo lugar. No es para pacientes, es para que la clínica funcione por dentro.

---

## 0:00-0:15 · Apertura (sin diapositiva, mirando al jurado)

> “Buenos días. MediCore es el sistema que ordena toda la clínica: agenda, pacientes, recetas, avisos y reportes en un solo lugar. No es una app para pacientes; es para que la clínica funcione por dentro.”

**[Pausa. Mostrar portada.]**

## 0:15-0:40 · El problema (diapositiva 2)

> “Hoy, de 600 citas al mes, se pierden 144 porque la gente no aparece. Y la recepción gasta 120 horas al mes solo llamando para confirmar. Eso son 28.800 dólares al año que se van.”

**[Pausa. Mostrar diapositiva 3.]**

## 0:40-1:05 · La apuesta (diapositiva 3)

> “Con recordatorios automáticos cada 15 segundos, el ausentismo baja de 24 a 8,5 %. El flujo neto son 18.400 dólares al año: la inversión se recupera en 9,8 meses y en tres años devuelve el 268 %.”

**[Pausa. Mostrar agenda en modo Kanban.]**

## 1:05-1:35 · La demostración (diapositiva 8 + agenda en vivo)

> “Una cita nace, el paciente llega, entra a consulta, se emite la receta y queda cerrada. Dos reglas simples: nadie agenda dos veces el mismo horario, y no se da receta si el paciente no está en consulta. Cada persona ve solo lo que le toca: recepción la agenda, el médico sus citas, administración los números.”

**[Pausa. Mostrar diapositiva “MediCore en una frase + traducción”.]**

## 1:35-1:50 · Confianza y escala (diapositivas de crecimiento y preguntas)

> “Si falla una parte, no cae todo: están separadas. Si mañana hay 12 doctores u otra sucursal, se conectan igual. Y si algo falla, queda registrado: 2.757 registros en un día y sabemos dónde.”

## 1:50-2:00 · Cierre (frase final)

> “Con 600 citas al mes, hoy se pierden 144. Con MediCore bajamos eso a 8,5 %, la inversión se recupera en 9,8 meses y en 3 años devuelve 268 %. Gracias.”

---

## Si te preguntan

- **¿Y si se cae?** “Tenemos logs diarios, 2.757 registros en un solo día, y sabemos exactamente dónde falló. Los 2 errores reales que tuvimos fueron de Swagger, no de citas.”
- **¿Y la seguridad?** “Token que dura 8 horas y expira, contraseña con 100.000 iteraciones de cifrado, y el backend vuelve a validar todo aunque alguien intente entrar desde el frontend.”
- **¿Y si un médico se equivoca?** “La receta no se borra, se anula lógicamente y queda el historial. Todo queda registrado.”
- **¿Los números ya pasaron?** “Son las metas del caso de negocio, no un resultado medido después de implantar.”

## Traducción rápida si se te escapa un tecnicismo

| No digas | Decí |
|---|---|
| Microservicios | Partes separadas: si falla una, no cae todo. |
| JWT / roles | Una llave temporal con el perfil de cada persona. |
| Horario con bloqueo | Nadie puede apartar dos veces el mismo espacio. |
| Anulación lógica | La receta no se borra: queda anulada con su motivo. |
| Incidentes simulados | Ejemplos de fallos para practicar, no problemas reales. |

Archivos relacionados: `EXPO_MediCore_UPES_Presentacion.html` (26 diapositivas, notas con **N**) y `EXPO_MediCore_UPES_Informe.docx` (informe completo).
