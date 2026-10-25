# Exposición — Mario: skill de Unit Testing y cobertura

> Rama: `feature/unit-testing-coverage` · PR: [#16](https://github.com/AlexiaPapadie24/CampusMarket_2026/pull/16)
> Base: `main` en `6ef7268` (incluye el PR #15 de Laura: EF Core + tests de integración).

---

## 0. Análisis del repositorio (Fase 1)

- **Framework:** `net10.0` (no .NET Core 3.1 ni .NET 6/7/8), SDK 10.0.401, ASP.NET Core minimal APIs.
- **Solución:** `CampusMarket.slnx` con tres proyectos: `src/CampusMarket.Api`, `tests/CampusMarket.UnitTests` y `tests/CampusMarket.IntegrationTests`.
- **Capas de la API (vertical slices):** `Domain/` (Listing, Member, Reservation, ValueObjects), `Features/` (un slice por caso de uso: Create/Get/Update/Delete/Publish de listings, Create/Get/Update/Delete de members y ReserveListing), `Common/` (`Result`, `Error`, CQRS) e `Infrastructure/` (repositorios en memoria y EF Core/SQLite).
- **Tests existentes:** `tests/CampusMarket.UnitTests` (xUnit, `TestData`, `ResultAssert`, fakes a mano) y `tests/CampusMarket.IntegrationTests` (xUnit + `WebApplicationFactory` + SQLite en memoria).
- **Dónde aplico mi parte:** la skill `unit-testing`, los tests unitarios que faltaban, la configuración de cobertura (coverlet + ReportGenerator) en ambos proyectos de test, las exclusiones justificadas y las 5 líneas del README.

---

## 1. Qué he hecho

Mi parte de la asignación es la **skill `unit-testing`** y todo lo que la rodea: tests unitarios, cobertura, exclusiones justificadas y documentación.

### 1.1. La skill

He creado `.claude/skills/unit-testing/SKILL.md`, una de las cinco skills del equipo (junto a `cqrs`, `efcore-sqlite-repositories`, `integration-testing` y `code-review`). Define:

- **Reglas duras:** xUnit, sin librerías de mocking, fakes escritos a mano, un comportamiento por test, patrón Arrange–Act–Assert, tiempo inyectado con `FixedTimeProvider`.
- **Forma de los tests:** nombres `<Método>_<Escenario>_<ResultadoEsperado>`, aserciones sobre `Result` y sobre el estado persistido.
- **Fakes reutilizables:** `FixedTimeProvider`, `FailingUnitOfWork` y decoradores `Failing*Repository`.
- **Configuración de cobertura:** coverlet.msbuild, ReportGenerator, comandos exactos y filtros.
- **Exclusiones permitidas:** tabla con la justificación de cada una.
- **Las 5 líneas del README** y un **auto-chequeo** final (build, tests, informe, nombres, ausencia de Moq, ausencia de reloj de pared, coherencia de exclusiones).

### 1.2. Los tests

Partiendo de los 158 tests que ya existían, he añadido **90 tests** (total **248**) y he completado ramas que no estaban cubiertas:

| Fichero nuevo | Qué cubre |
|---|---|
| `Features/Listings/PublishListingHandlerTests.cs` | Publicar un borrador, no encontrado, no propietario, no borrador, fallo del repositorio y fallo del Unit of Work, más el mapeo de `PublishListingResponse`. |
| `Features/Reservations/ReserveListingHandlerTests.cs` | Reserva correcta, comprador/listing inexistente, expiración perezosa a las 48 h, límite de 3 reservas activas, reservar tu propio listing, vendido, no disponible, y los tres fallos de persistencia. |
| `Infrastructure/InMemoryReservationRepositoryTests.cs` | `Add` (incluido duplicado), `GetById`, `GetActiveByListingId`, `GetByBuyerId`, `GetAll` (snapshot), `Update`, `Delete`. |
| `Common/ErrorHttpExtensionsTests.cs` | Mapeo `ErrorType` → 400/403/404/409, éxito 200, callback `onSuccess` (201), fallo y tipo desconocido. |
| `Common/ErrorTests.cs` y `Common/ResultTests.cs` | Factorías de `Error` y contrato de `Result`/`Result<T>` (incluidos los casos nulos y el acceso a `Value` en un fallo). |
| `Features/Listings/ListingValidationTests.cs` | Título, categoría, condición, precios y edad: válidos, límites y errores. |
| `Features/Members/MemberValidationTests.cs` | Nombre y email: válidos, límites, obligatorios, formato y longitud. |
| `Fakes/` | `FixedTimeProvider`, `FailingUnitOfWork`, `FailingListingRepository`, `FailingMemberRepository`, `FailingReservationRepository`. |

Además he ampliado los tests existentes de `CreateMember`, `DeleteMember`, `CreateListing`, `DeleteListing`, `UpdateListing` y `UpdateMember` para cubrir sus ramas de error (repositorio y Unit of Work).

### 1.3. La cobertura

- `coverlet.msbuild` añadido al proyecto de tests.
- ReportGenerator instalado como **herramienta local** (`dotnet-tools.json`), no global.
- Configuración de cobertura en `CampusMarket.UnitTests.csproj`: formato Cobertura, filtro de ensamblado, exclusiones y atributos generados.
- Informe HTML + XML + resumen de texto generado con ReportGenerator.

**Resultado (unitario, integración y combinado):**

| Métrica | Valor |
|---|---|
| Líneas (unitario) | **99,8 %** (760/761) |
| Ramas (unitario) | **98 %** (246/251) |
| Métodos (unitario) | **100 %** (112/112) |
| Líneas (integración) | 61,4 % (827/1345) |
| Ramas (integración) | 33,8 % (125/369) |
| Métodos (integración) | 62,3 % (126/202) |
| Líneas (combinado) | **85,4 %** (1149/1345) |
| Ramas (combinado) | 75,3 % (278/369) |
| Métodos (combinado) | 87,6 % (177/202) |
| Tests unitarios | **248/248** |
| Tests de integración | **3/3** (PR #15) |
| Build | **0 errores, 0 warnings** |

La única línea sin cubrir en el alcance unitario es `CreateMemberHandler.cs:34`, una comprobación defensiva inalcanzable (la validación previa aplica las mismas reglas que `Member.Create`). Está documentada en `docs/coverage/EXCLUSIONS.md`.

### 1.4. Documentación

- `docs/coverage/EXCLUSIONS.md`: cada exclusión con su justificación.
- `README.md`: **exactamente 5 líneas** con los comandos para ejecutar los tests y abrir el informe.
- `PROMPTS.md`: entrada real del run de mi skill, con los fallos encontrados, el cambio en la skill y el resultado de la re-ejecución.
- Este `exposicion_mario.md`.

---

## 2. Por qué lo he hecho así

### 2.1. xUnit y fakes a mano, sin Moq

Moq genera dobles en tiempo de ejecución y esconde el contrato. Un fake escrito a mano implementa la interfaz real: si mañana cambia `IListingRepository`, el compilador me obliga a actualizar el fake. Además, los fakes son de diez líneas y se leen sin conocer ninguna API de mocking.

La estrategia es **usar el código real siempre que se pueda**:

- Camino feliz y errores de dominio → `InMemory*Repository` reales.
- Ramas que el código real no puede producir (un `AddAsync` que falla, un `SaveChangesAsync` que falla, un borrado que pierde la carrera) → decorador que falla solo en esa llamada.

Así el test no prueba el fake: prueba el handler con el repositorio real, y solo simula lo imposible.

### 2.2. `FixedTimeProvider` y no `DateTimeOffset.UtcNow`

La reserva caduca a las 48 horas. Si el test usara el reloj real, sería lento o frágil. Con `FixedTimeProvider` el instante es determinista y puedo avanzar el reloj para probar la expiración sin esperar. Es el mismo patrón que usa .NET con `TimeProvider`.

### 2.3. Un comportamiento por test y nombres explícitos

Cada test responde a una pregunta. El nombre `HandleAsync_ReturnsConflict_WhenListingIsNotDraft` dice qué se prueba y qué se espera. Cuando falla, el nombre del test ya es el diagnóstico. Esto es especialmente importante en un equipo de cuatro personas: el test es documentación ejecutable.

### 2.4. El alcance de cobertura: unitario ≠ integración

El proyecto tiene dos niveles de test:

- **Unitario** (`CampusMarket.UnitTests`): dominio, handlers, validadores, repositorios en memoria y mapeo de errores.
- **Integración** (`CampusMarket.IntegrationTests`, PR #15): EF Core + SQLite real y `WebApplicationFactory`.

Por eso excluyo del alcance unitario:

- `Program` y `*Endpoint*`: son el adaptador HTTP y el composition root; los cubren los tests de integración y las colecciones Postman.
- `*Module` y `PersistenceServiceCollectionExtensions`: solo cableado de DI.
- `*Request`: DTOs de entrada sin lógica.
- `Infrastructure/Ef/*`: adaptadores EF Core; su contrato es la base de datos, así que los cubre el proyecto de integración. Testearlos con unitarios sería testear EF Core, no nuestra lógica.
- Código generado por el compilador o por source generators.

El proyecto de integración también tiene coverlet configurado (sin exclusiones de negocio), así que genera su propio Cobertura y ReportGenerator fusiona ambos en un informe combinado. Así el número unitario mide la lógica y el combinado demuestra que EF Core y los endpoints no quedan sin probar.

Todas las exclusiones están en `docs/coverage/EXCLUSIONS.md` con una línea de justificación, como pide la asignación.

### 2.5. coverlet + ReportGenerator como herramienta local

- `coverlet.msbuild` se activa con `/p:CollectCoverage=true`; un `dotnet test` normal sigue siendo rápido.
- ReportGenerator se instala con `dotnet tool restore` desde `dotnet-tools.json`: la versión queda fijada en el repositorio y cualquiera obtiene el mismo informe. No depende de una instalación global de la máquina.

### 2.6. No tocar producción para subir cobertura

La línea inalcanzable de `CreateMemberHandler` se queda como guarda defensiva y se documenta; no se añade un fake artificial ni se borra código para que el número suba. La cobertura es una consecuencia de los tests, no el objetivo en sí.

---

## 3. Cómo funciona (guía rápida)

### 3.1. Requisitos

- .NET SDK 10.0.4xx (`dotnet --version`).
- Desde la raíz del repositorio.

### 3.2. Ejecutar los tests

```bash
dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj
```

Salida esperada: `Correctas! - Con error: 0, Superado: 248, Omitido: 0, Total: 248`.

### 3.3. Ejecutar con cobertura

```bash
dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj /p:CollectCoverage=true
```

Genera `tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml` e imprime la tabla de línea/rama/método.

### 3.4. Generar el informe HTML

```bash
dotnet tool restore
dotnet tool run reportgenerator \
  -reports:tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml \
  -targetdir:tests/CampusMarket.UnitTests/TestResults/coverage/report \
  -reporttypes:"Html;TextSummary;Cobertura"
```

### 3.5. Verlo

```bash
xdg-open tests/CampusMarket.UnitTests/TestResults/coverage/report/index.html
```

En el informe se puede navegar por clase, ver las líneas cubiertas en verde y las no cubiertas en rojo, y comprobar las ramas.

### 3.6. Tests de integración (contexto)

```bash
dotnet test tests/CampusMarket.IntegrationTests/CampusMarket.IntegrationTests.csproj
```

Salida esperada: `3/3` correctos. Cubren la persistencia EF Core/SQLite que queda fuera del alcance unitario.

### 3.7. Cobertura de integración

```bash
dotnet test tests/CampusMarket.IntegrationTests/CampusMarket.IntegrationTests.csproj /p:CollectCoverage=true
```

Genera `tests/CampusMarket.IntegrationTests/TestResults/coverage/coverage.cobertura.xml` (61,4 % de líneas: cubre EF Core, endpoints y `Program`).

### 3.8. Informe combinado (unitario + integración)

```bash
dotnet tool run reportgenerator \
  -reports:"tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml;tests/CampusMarket.IntegrationTests/TestResults/coverage/coverage.cobertura.xml" \
  -targetdir:tests/CampusMarket.IntegrationTests/TestResults/coverage/combined \
  -reporttypes:"Html;TextSummary;Cobertura"
```

Abre `tests/CampusMarket.IntegrationTests/TestResults/coverage/combined/index.html` para ver el 85,4 % combinado.

### 3.9. Añadir un test nuevo

1. Copia la forma de un test existente del mismo slice.
2. Usa `TestData` para construir el agregado y `ResultAssert.Failed` para errores esperados.
3. Si necesitas una rama imposible con el repositorio real, usa o amplía un `Failing*Repository` de `Fakes/`.
4. Si el test depende del tiempo, inyecta `FixedTimeProvider`.
5. Ejecuta `dotnet test` y luego `/p:CollectCoverage=true` para comprobar que la clase sigue al 100 %.

---

## 4. Puntos clave para la exposición

### Argumentos fuertes

- **La skill es ejecutable, no decorativa:** contiene comandos, formas de código, una tabla de exclusiones y un auto-chequeo. Cualquiera del equipo puede pedir “testea el slice X” y obtener el mismo resultado.
- **158 → 248 tests unitarios (+90) y 3 de integración, con 0 warnings** y sin tocar el comportamiento de producción.
- **99,8 % de líneas, 98 % de ramas y 100 % de métodos** en el alcance unitario, con **cada exclusión justificada** en `docs/coverage/EXCLUSIONS.md`.
- **Cobertura en los dos proyectos de test:** unitario 99,8 % y combinado 85,4 %; el combinado incluye EF Core, endpoints y `Program`, así que no hay código "escondido" tras las exclusiones.
- **Separación de responsabilidades:** unitario para dominio/handlers; integración para EF Core; Postman para la API. No duplicamos tests entre niveles.
- **Fakes a mano:** el compilador verifica el contrato; no hay magia de mocking.
- **Determinismo:** reloj inyectado y sin `Thread.Sleep`; los tests tardan ~150 ms.
- **Evidencia real de mejora de la skill:** el primer intento falló en 8 tests de `IResult` (faltaba DI), en 1 test de cultura (`100,50` vs `100.50`) y bajó al 72,3 % al entrar EF Core; los tres problemas están documentados en `PROMPTS.md` con el cambio aplicado y el resultado de la re-ejecución.

### Posibles preguntas y respuesta corta

- **¿Por qué no usáis Moq?** Porque un fake a mano implementa la interfaz real y el compilador detecta cualquier cambio de contrato; además, evita una dependencia y deja explícito qué se simula.
- **¿Por qué no llegáis al 100 %?** Queda una línea: una comprobación defensiva inalcanzable porque la validación previa aplica las mismas reglas. Se documenta en lugar de borrarla o forzarla con un fake artificial.
- **¿Por qué excluís EF Core?** Porque su contrato es la base de datos. Se prueba con SQLite real en `CampusMarket.IntegrationTests`; además, el informe combinado lo incluye y muestra la cobertura end-to-end. Un unitario con un `DbContext` simulado probaría EF Core, no nuestra lógica.
- **¿Por qué excluís endpoints y `Program`?** Son el adaptador HTTP y el composition root: no tienen lógica propia (regla 6 de la skill `cqrs`) y los cubren Postman y los tests de integración.
- **¿Cómo sé que el informe es reproducible?** `dotnet-tools.json` fija la versión de ReportGenerator y la configuración de coverlet vive en el `.csproj`; los comandos están en el README y en la skill.
- **¿Qué pasa si cambia la cultura de la máquina?** El test de `Money.ToString` no asume el separador decimal; el resto de tests no formatea números.
- **¿Los tests son frágiles?** No: no dependen del reloj real, no comparten estado (cada clase crea sus repositorios), y las aserciones miran el `Result` y el estado persistido, no detalles internos.

### Guion de demo (3 minutos)

1. Abrir `.claude/skills/unit-testing/SKILL.md` y señalar las reglas duras y la tabla de exclusiones (30 s).
2. Ejecutar `dotnet test` y mostrar **248/248** (20 s).
3. Ejecutar con `/p:CollectCoverage=true` y mostrar la tabla **99,8 / 98 / 100** (20 s).
4. Generar el informe y abrir `index.html`; enseñar una clase al 100 % y la línea roja documentada (40 s).
5. Abrir `docs/coverage/EXCLUSIONS.md` y explicar por qué EF Core y los endpoints están fuera del alcance unitario (40 s).
6. Cerrar con `PROMPTS.md`: el fallo real, el cambio en la skill y la re-ejecución en verde (30 s).

---

## 5. Comandos de referencia

```bash
# build
dotnet build CampusMarket.slnx

# unitarios
dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj

# unitarios + cobertura
dotnet test tests/CampusMarket.UnitTests/CampusMarket.UnitTests.csproj /p:CollectCoverage=true

# informe HTML/XML
dotnet tool restore
dotnet tool run reportgenerator \
  -reports:tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml \
  -targetdir:tests/CampusMarket.UnitTests/TestResults/coverage/report \
  -reporttypes:"Html;TextSummary;Cobertura"

# integración
dotnet test tests/CampusMarket.IntegrationTests/CampusMarket.IntegrationTests.csproj

# integración + cobertura
dotnet test tests/CampusMarket.IntegrationTests/CampusMarket.IntegrationTests.csproj /p:CollectCoverage=true

# informe combinado (unitario + integración)
dotnet tool run reportgenerator \
  -reports:"tests/CampusMarket.UnitTests/TestResults/coverage/coverage.cobertura.xml;tests/CampusMarket.IntegrationTests/TestResults/coverage/coverage.cobertura.xml" \
  -targetdir:tests/CampusMarket.IntegrationTests/TestResults/coverage/combined \
  -reporttypes:"Html;TextSummary;Cobertura"

# solución completa
dotnet test CampusMarket.slnx
```
