using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Domain.Trazabilidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using AlmacenEntidad = BovedaWMS.Domain.Almacen.Almacen;

namespace BovedaWMS.Infrastructure.Pedidos;

/// <summary>
/// Clientes y pedidos manuales por empresa (spec-004). Toda consulta se acota
/// a la empresa del token (R-12); un id de otra empresa responde 404.
/// </summary>
public class PedidosService(BovedaWMSDbContext db) : IPedidosService
{
    public async Task<PagedResult<ClienteDto>> ListarClientesAsync(
        Guid empresaId, string? search, int page, int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Set<Cliente>()
            .AsNoTracking()
            .Where(c => c.EmpresaId == empresaId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.Nombre.ToLower().Contains(term) ||
                (c.Email != null && c.Email.ToLower().Contains(term)) ||
                (c.Telefono != null && c.Telefono.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var clientes = await query
            .OrderBy(c => c.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<ClienteDto>(
            clientes.Select(MapCliente).ToList(), total, page, pageSize);
    }

    public async Task<ClienteDto> CrearClienteAsync(
        CrearClienteRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var (tipo, nombre, email, telefono, direccion) = NormalizarCliente(
            request.Tipo, request.Nombre, request.Email, request.Telefono, request.Direccion);

        var ahora = DateTime.UtcNow;
        var cliente = new Cliente
        {
            EmpresaId = empresaId,
            Tipo = tipo,
            Nombre = nombre,
            Email = email,
            Telefono = telefono,
            Direccion = direccion,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };

        db.Set<Cliente>().Add(cliente);
        await db.SaveChangesAsync(ct);
        return MapCliente(cliente);
    }

    public async Task<ClienteDto> EditarClienteAsync(
        Guid clienteId, EditarClienteRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var cliente = await db.Set<Cliente>()
                .FirstOrDefaultAsync(c => c.Id == clienteId && c.EmpresaId == empresaId, ct)
            ?? throw PedidosException.NoEncontrado("Cliente no encontrado en tu empresa.");

        var (tipo, nombre, email, telefono, direccion) = NormalizarCliente(
            request.Tipo, request.Nombre, request.Email, request.Telefono, request.Direccion);

        cliente.Tipo = tipo;
        cliente.Nombre = nombre;
        cliente.Email = email;
        cliente.Telefono = telefono;
        cliente.Direccion = direccion;
        cliente.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapCliente(cliente);
    }

    public async Task<PagedResult<PedidoResumenDto>> ListarPedidosAsync(
        Guid empresaId, string? estado, Guid? almacenId, Guid? clienteId, string? search,
        int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Set<Pedido>()
            .AsNoTracking()
            .Where(p => p.EmpresaId == empresaId);

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoLimpio = estado.Trim();
            query = query.Where(p => p.Estado == estadoLimpio);
        }
        if (almacenId is { } filtroAlmacen)
            query = query.Where(p => p.AlmacenId == filtroAlmacen);
        if (clienteId is { } filtroCliente)
            query = query.Where(p => p.ClienteId == filtroCliente);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Numero.ToLower().Contains(term) ||
                p.Cliente.Nombre.ToLower().Contains(term) ||
                p.DireccionEntrega.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var pedidos = await query
            .Include(p => p.Cliente)
            .Include(p => p.Almacen)
            .Include(p => p.Lineas)
            .OrderByDescending(p => p.CreadoEn)
            .ThenByDescending(p => p.Numero)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<PedidoResumenDto>(
            pedidos.Select(MapResumen).ToList(), total, page, pageSize);
    }

    public async Task<PedidoDto> ObtenerPedidoAsync(
        Guid pedidoId, Guid empresaId, CancellationToken ct = default)
    {
        var pedido = await db.Set<Pedido>()
                .AsNoTracking()
                .Include(p => p.Cliente)
                .Include(p => p.Almacen)
                .Include(p => p.Lineas)
                    .ThenInclude(l => l.Producto)
                        .ThenInclude(pr => pr.UnidadMedida)
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.EmpresaId == empresaId, ct)
            ?? throw PedidosException.NoEncontrado("Pedido no encontrado en tu empresa.");

        var unidadIds = pedido.Lineas.Select(l => l.Producto.UnidadMedidaId).Distinct().ToList();
        var configs = await db.Set<EmpresaUnidadMedida>()
            .AsNoTracking()
            .Include(e => e.UnidadMedida)
            .Where(e => e.EmpresaId == empresaId && unidadIds.Contains(e.UnidadMedidaId))
            .ToDictionaryAsync(e => e.UnidadMedidaId, ct);

        return MapPedido(pedido, configs);
    }

    public async Task<PedidoDto> CrearPedidoAsync(
        CrearPedidoRequest request, Guid empresaId, Guid usuarioId, string actorRol,
        CancellationToken ct = default)
    {
        var datos = await ValidarPedidoAsync(
            request.ClienteId, request.AlmacenId, request.DireccionEntrega,
            request.VentanaEntregaInicio, request.VentanaEntregaFin, request.Notas,
            request.Lineas, empresaId, ct);

        for (var intento = 0; intento < 3; intento++)
        {
            var numero = await GenerarNumeroAsync(empresaId, ct);
            var ahora = DateTime.UtcNow;
            var pedido = new Pedido
            {
                EmpresaId = empresaId,
                AlmacenId = request.AlmacenId,
                ClienteId = request.ClienteId,
                Numero = numero,
                Estado = EstadosPedido.Registrado,
                DireccionEntrega = datos.Direccion,
                VentanaEntregaInicio = datos.VentanaInicio,
                VentanaEntregaFin = datos.VentanaFin,
                Notas = datos.Notas,
                CreadoPorId = usuarioId,
                CreadoEn = ahora,
                ActualizadoEn = ahora,
                Lineas = datos.Lineas.Select(l => new PedidoLinea
                {
                    ProductoId = l.ProductoId,
                    Cantidad = l.Cantidad,
                }).ToList(),
            };

            var evento = new EventoTrazabilidad
            {
                EmpresaId = empresaId,
                PedidoId = pedido.Id,
                EstadoAnterior = null,
                EstadoNuevo = EstadosPedido.Registrado,
                UsuarioId = usuarioId,
                ActorRol = actorRol,
                Nota = "Pedido creado manualmente.",
                CreadoEn = ahora,
            };

            // Pedido + líneas + evento inicial en un único SaveChanges (transacción, R-01).
            db.Set<Pedido>().Add(pedido);
            db.Set<EventoTrazabilidad>().Add(evento);

            try
            {
                await db.SaveChangesAsync(ct);
                return await ObtenerPedidoAsync(pedido.Id, empresaId, ct);
            }
            catch (DbUpdateException ex) when (EsColisionDeNumero(ex) && intento < 2)
            {
                // Otro alta simultánea tomó el mismo correlativo: se recalcula.
                db.ChangeTracker.Clear();
            }
        }

        throw new InvalidOperationException("No se pudo generar un número de pedido único.");
    }

    public async Task<PedidoDto> EditarPedidoAsync(
        Guid pedidoId, EditarPedidoRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var pedido = await db.Set<Pedido>()
                .Include(p => p.Lineas)
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.EmpresaId == empresaId, ct)
            ?? throw PedidosException.NoEncontrado("Pedido no encontrado en tu empresa.");

        if (pedido.Estado != EstadosPedido.Registrado)
            throw PedidosException.PedidoNoEditable();

        var datos = await ValidarPedidoAsync(
            request.ClienteId, request.AlmacenId, request.DireccionEntrega,
            request.VentanaEntregaInicio, request.VentanaEntregaFin, request.Notas,
            request.Lineas, empresaId, ct);

        pedido.ClienteId = request.ClienteId;
        pedido.AlmacenId = request.AlmacenId;
        pedido.DireccionEntrega = datos.Direccion;
        pedido.VentanaEntregaInicio = datos.VentanaInicio;
        pedido.VentanaEntregaFin = datos.VentanaFin;
        pedido.Notas = datos.Notas;
        pedido.ActualizadoEn = DateTime.UtcNow;

        // Reemplaza líneas reutilizando las que mantienen producto para no
        // chocar con la unicidad (pedido_id, producto_id).
        var nuevas = datos.Lineas.ToDictionary(l => l.ProductoId);
        foreach (var existente in pedido.Lineas.ToList())
        {
            if (nuevas.Remove(existente.ProductoId, out var linea))
                existente.Cantidad = linea.Cantidad;
            else
                db.Set<PedidoLinea>().Remove(existente);
        }
        foreach (var linea in nuevas.Values)
        {
            var nuevaLinea = new PedidoLinea
            {
                PedidoId = pedido.Id,
                ProductoId = linea.ProductoId,
                Cantidad = linea.Cantidad,
            };
            pedido.Lineas.Add(nuevaLinea);
            db.Set<PedidoLinea>().Add(nuevaLinea);
        }

        await db.SaveChangesAsync(ct);
        return await ObtenerPedidoAsync(pedido.Id, empresaId, ct);
    }

    /// <summary>
    /// Transición de estado según el mapa de <see cref="TransaccionesPedido"/>
    /// y el actor autorizado (R-09). El cambio de estado y su evento de
    /// trazabilidad se guardan en una única transacción (R-01).
    /// </summary>
    public async Task<PedidoDto> TransicionarEstadoAsync(
        Guid pedidoId, TransaccionPedidoRequest request, Guid empresaId,
        Guid usuarioId, string actorRol, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.EstadoNuevo))
            throw PedidosException.DatosInvalidos("El estado nuevo es obligatorio.");
        if (!EstadosPedido.Todos.Contains(request.EstadoNuevo))
            throw PedidosException.DatosInvalidos(
                $"El estado «{request.EstadoNuevo}» no es un estado conocido.");

        var pedido = await db.Set<Pedido>()
                .Include(p => p.Cliente)
                .Include(p => p.Almacen)
                .Include(p => p.Lineas)
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.EmpresaId == empresaId, ct)
            ?? throw PedidosException.NoEncontrado("Pedido no encontrado en tu empresa.");

        // Tabla de transiciones (dominio) + actor por rol (R-09).
        if (!TransaccionesPedido.TieneTransaccion(pedido.Estado, request.EstadoNuevo))
            throw PedidosException.PedidoTransicionInvalida();
        if (!TransaccionesPedido.TieneActor(pedido.Estado, request.EstadoNuevo, actorRol))
            throw AuthException.SinPermiso(actorRol);

        var transaccion = TransaccionesPedido.ObtenerTransaccion(pedido.Estado, request.EstadoNuevo)!;
        if (transaccion.RequiereMotivo && string.IsNullOrWhiteSpace(request.Motivo))
            throw PedidosException.DatosInvalidos("La cancelación requiere un motivo.");

        var estadoAnterior = pedido.Estado;
        var nota = request.Nota?.Trim();
        if (request.EstadoNuevo == EstadosPedido.Cancelado)
            nota = request.Motivo?.Trim();

        // Si ya hay transacción activa se usa; si el proveedor lo soporta se
        // inicia una explícita para que el cambio y el evento queden juntos.
        var gestionarTransaccion = db.Database.CurrentTransaction is null && db.Database.IsRelational();
        if (gestionarTransaccion)
            db.Database.BeginTransaction();
        try
        {
            pedido.Estado = request.EstadoNuevo;
            if (request.EstadoNuevo == EstadosPedido.Cancelado)
                pedido.MotivoCancelacion = request.Motivo?.Trim();
            pedido.ActualizadoEn = DateTime.UtcNow;

            var evento = new EventoTrazabilidad
            {
                EmpresaId = empresaId,
                PedidoId = pedido.Id,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = request.EstadoNuevo,
                UsuarioId = usuarioId,
                ActorRol = actorRol,
                Nota = nota,
                CreadoEn = DateTime.UtcNow,
            };
            db.Set<EventoTrazabilidad>().Add(evento);

            await db.SaveChangesAsync(ct);
        }
        catch
        {
            if (gestionarTransaccion)
                db.Database.RollbackTransaction();
            throw;
        }
        if (gestionarTransaccion)
            db.Database.CommitTransaction();

        return await ObtenerPedidoAsync(pedido.Id, empresaId, ct);
    }

    /// <summary>Línea de tiempo de eventos del pedido, ordenada por fecha (CA-05).</summary>
    public async Task<PagedResult<EventoDto>> ObtenerEventosAsync(
        Guid pedidoId, Guid empresaId, int page, int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var existe = await db.Set<Pedido>()
            .AsNoTracking()
            .AnyAsync(p => p.Id == pedidoId && p.EmpresaId == empresaId, ct);
        if (!existe)
            throw PedidosException.NoEncontrado("Pedido no encontrado en tu empresa.");

        var query = db.Set<EventoTrazabilidad>()
            .AsNoTracking()
            .Where(e => e.PedidoId == pedidoId)
            .OrderBy(e => e.CreadoEn)
            .ThenBy(e => e.Id);

        var total = await query.CountAsync(ct);
        var eventos = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<EventoDto>(
            eventos.Select(MapEvento).ToList(), total, page, pageSize);
    }

    private async Task<DatosPedidoValidados> ValidarPedidoAsync(
        Guid clienteId, Guid almacenId, string? direccionEntrega,
        DateOnly? ventanaInicio, DateOnly? ventanaFin, string? notas,
        IReadOnlyList<CrearPedidoLineaRequest>? lineas, Guid empresaId,
        CancellationToken ct)
    {
        var direccion = direccionEntrega?.Trim();
        if (string.IsNullOrWhiteSpace(direccion))
            throw PedidosException.DatosInvalidos("Falta la dirección de entrega.");
        if (direccion.Length > 300)
            throw PedidosException.DatosInvalidos("La dirección de entrega supera 300 caracteres.");

        var notasLimpias = notas?.Trim();
        if (string.IsNullOrWhiteSpace(notasLimpias)) notasLimpias = null;
        else if (notasLimpias.Length > 1000)
            throw PedidosException.DatosInvalidos("Las notas superan 1000 caracteres.");

        if (ventanaInicio is { } inicio && ventanaFin is { } fin && fin < inicio)
            throw PedidosException.DatosInvalidos(
                "El fin de la ventana de entrega no puede ser anterior a su inicio.");

        if (lineas is null || lineas.Count == 0)
            throw PedidosException.DatosInvalidos("El pedido debe tener al menos una línea (R-04).");

        var cantidades = new Dictionary<Guid, decimal>();
        var lineasOriginales = new List<(Guid ProductoId, decimal Cantidad)>();
        foreach (var linea in lineas)
        {
            if (linea.ProductoId == Guid.Empty)
                throw PedidosException.DatosInvalidos("Una línea no indica el producto.");
            if (linea.Cantidad <= 0)
                throw PedidosException.DatosInvalidos("Cada cantidad debe ser mayor que cero (R-04).");
            lineasOriginales.Add((linea.ProductoId, linea.Cantidad));
            cantidades[linea.ProductoId] = cantidades.GetValueOrDefault(linea.ProductoId) + linea.Cantidad;
        }

        var clienteExiste = await db.Set<Cliente>()
            .AnyAsync(c => c.Id == clienteId && c.EmpresaId == empresaId, ct);
        if (!clienteExiste)
            throw PedidosException.NoEncontrado("Cliente no encontrado en tu empresa.");

        var almacen = await db.Set<AlmacenEntidad>()
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == almacenId && a.EmpresaId == empresaId, ct)
            ?? throw PedidosException.NoEncontrado("Almacén no encontrado en tu empresa.");
        if (!almacen.Activo)
            throw PedidosException.DatosInvalidos(
                $"El almacén «{almacen.Codigo} · {almacen.Nombre}» está inactivo.");

        var ids = cantidades.Keys.ToList();
        var productos = await db.Set<Producto>()
            .AsNoTracking()
            .Include(p => p.UnidadMedida)
            .Where(p => p.EmpresaId == empresaId && ids.Contains(p.Id))
            .ToListAsync(ct);

        if (productos.Count != ids.Count)
            throw PedidosException.NoEncontrado("Producto no encontrado en tu empresa.");

        var inactivo = productos.FirstOrDefault(p => !p.Activo);
        if (inactivo is not null)
            throw PedidosException.DatosInvalidos(
                $"El producto «{inactivo.Sku}» está inactivo y no puede añadirse.");

        var productosPorId = productos.ToDictionary(p => p.Id);
        var unidadIds = productos.Select(p => p.UnidadMedidaId).Distinct().ToList();
        var configs = await db.Set<EmpresaUnidadMedida>()
            .AsNoTracking()
            .Include(e => e.UnidadMedida)
            .Where(e => e.EmpresaId == empresaId && unidadIds.Contains(e.UnidadMedidaId))
            .ToDictionaryAsync(e => e.UnidadMedidaId, ct);

        // R-04 ampliada (ADR-0009): cada línea y el total agrupado deben
        // cumplir la configuración de la unidad del producto en la empresa.
        foreach (var (productoId, cantidad) in lineasOriginales)
        {
            var producto = productosPorId[productoId];
            var config = ObtenerConfiguracionUnidad(configs, producto);
            ValidarCantidadSegunUnidad(cantidad, producto, config, esTotalAgrupado: false);
        }

        if (cantidades.Count != lineasOriginales.Count)
        {
            foreach (var (productoId, total) in cantidades)
            {
                var producto = productosPorId[productoId];
                var config = ObtenerConfiguracionUnidad(configs, producto);
                ValidarCantidadSegunUnidad(total, producto, config, esTotalAgrupado: true);
            }
        }

        // Agrupa líneas repetidas del mismo producto sumando cantidades.
        return new DatosPedidoValidados(
            direccion, ventanaInicio, ventanaFin, notasLimpias,
            cantidades.Select(c => new LineaValidada(c.Key, c.Value)).ToList());
    }

    private static EmpresaUnidadMedida ObtenerConfiguracionUnidad(
        IReadOnlyDictionary<Guid, EmpresaUnidadMedida> configs, Producto producto)
    {
        if (configs.TryGetValue(producto.UnidadMedidaId, out var config))
            return config;
        throw PedidosException.DatosInvalidos(
            $"La unidad de medida «{producto.UnidadMedida.Codigo}» del producto «{producto.Sku}» no está configurada en tu empresa.");
    }

    private static void ValidarCantidadSegunUnidad(
        decimal cantidad, Producto producto, EmpresaUnidadMedida config, bool esTotalAgrupado)
    {
        var unidad = config.UnidadMedida;
        var sufijo = esTotalAgrupado ? " (total agrupado del producto)" : string.Empty;

        if (UnidadMedidaReglas.TieneMasDecimales(cantidad, config.Decimales))
        {
            throw PedidosException.DatosInvalidos(
                $"La cantidad {cantidad} de «{producto.Sku}»{sufijo} supera los {config.Decimales} decimales permitidos para {unidad.Codigo}.");
        }

        if (cantidad < config.CantidadMinima)
        {
            throw PedidosException.DatosInvalidos(
                $"La cantidad {cantidad} de «{producto.Sku}»{sufijo} es menor que la cantidad mínima {config.CantidadMinima} {unidad.Codigo}.");
        }

        if ((cantidad - config.CantidadMinima) % config.Incremento != 0)
        {
            throw PedidosException.DatosInvalidos(
                $"La cantidad {cantidad} de «{producto.Sku}»{sufijo} debe avanzar de {config.Incremento} en {config.Incremento} a partir de {config.CantidadMinima} {unidad.Codigo}.");
        }
    }

    private async Task<string> GenerarNumeroAsync(Guid empresaId, CancellationToken ct)
    {
        var anio = DateTime.UtcNow.Year;
        var prefijo = $"PED-{anio}-";
        var numeros = await db.Set<Pedido>()
            .AsNoTracking()
            .Where(p => p.EmpresaId == empresaId && p.Numero.StartsWith(prefijo))
            .Select(p => p.Numero)
            .ToListAsync(ct);

        var maximo = 0;
        foreach (var numero in numeros)
        {
            if (int.TryParse(numero.AsSpan(prefijo.Length), out var correlativo) && correlativo > maximo)
                maximo = correlativo;
        }

        return $"{prefijo}{maximo + 1:D4}";
    }

    private static bool EsColisionDeNumero(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: "23505" } pg &&
        pg.ConstraintName == "IX_pedidos_EmpresaId_Numero";

    private static (string Tipo, string Nombre, string? Email, string? Telefono, string? Direccion)
        NormalizarCliente(
            string? tipo, string? nombre, string? email, string? telefono, string? direccion)
    {
        var tipoLimpio = tipo?.Trim().ToLowerInvariant();
        if (tipoLimpio is not ("persona" or "empresa"))
            throw PedidosException.DatosInvalidos("El tipo de cliente debe ser «persona» o «empresa».");

        var nombreLimpio = nombre?.Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
            throw PedidosException.DatosInvalidos("Falta el nombre del cliente.");
        if (nombreLimpio.Length > 200)
            throw PedidosException.DatosInvalidos("El nombre del cliente supera 200 caracteres.");

        var emailLimpio = email?.Trim();
        if (string.IsNullOrWhiteSpace(emailLimpio)) emailLimpio = null;
        else if (emailLimpio.Length > 200)
            throw PedidosException.DatosInvalidos("El email del cliente supera 200 caracteres.");

        var telefonoLimpio = telefono?.Trim();
        if (string.IsNullOrWhiteSpace(telefonoLimpio)) telefonoLimpio = null;
        else if (telefonoLimpio.Length > 30)
            throw PedidosException.DatosInvalidos("El teléfono del cliente supera 30 caracteres.");

        var direccionLimpia = direccion?.Trim();
        if (string.IsNullOrWhiteSpace(direccionLimpia)) direccionLimpia = null;
        else if (direccionLimpia.Length > 300)
            throw PedidosException.DatosInvalidos("La dirección del cliente supera 300 caracteres.");

        return (tipoLimpio, nombreLimpio, emailLimpio, telefonoLimpio, direccionLimpia);
    }

    private sealed record LineaValidada(Guid ProductoId, decimal Cantidad);

    private sealed record DatosPedidoValidados(
        string Direccion, DateOnly? VentanaInicio, DateOnly? VentanaFin, string? Notas,
        IReadOnlyList<LineaValidada> Lineas);

    private static ClienteDto MapCliente(Cliente c) => new(
        c.Id, c.EmpresaId, c.Tipo, c.Nombre, c.Email, c.Telefono, c.Direccion,
        c.CreadoEn, c.ActualizadoEn);

    private static EventoDto MapEvento(EventoTrazabilidad e) => new(
        e.Id, e.PedidoId, e.EstadoAnterior, e.EstadoNuevo, e.UsuarioId, e.ActorRol,
        e.Nota, e.CreadoEn);

    private static PedidoResumenDto MapResumen(Pedido p) => new(
        p.Id, p.Numero, p.Estado, p.ClienteId, p.Cliente.Nombre,
        p.AlmacenId, p.Almacen.Codigo, p.Almacen.Nombre, p.DireccionEntrega,
        p.Lineas.Count, p.CreadoEn, p.ActualizadoEn);

    private static PedidoDto MapPedido(
        Pedido p, IReadOnlyDictionary<Guid, EmpresaUnidadMedida> configs) => new(
        p.Id, p.EmpresaId, p.Numero, p.Estado, p.ClienteId, p.Cliente.Nombre,
        p.AlmacenId, p.Almacen.Codigo, p.Almacen.Nombre, p.DireccionEntrega,
        p.VentanaEntregaInicio, p.VentanaEntregaFin, p.Notas, p.MotivoCancelacion,
        p.CreadoPorId, p.CreadoEn, p.ActualizadoEn,
        p.Lineas
            .OrderBy(l => l.Producto.Nombre)
            .Select(l =>
            {
                var unidad = l.Producto.UnidadMedida;
                configs.TryGetValue(l.Producto.UnidadMedidaId, out var config);
                return new PedidoLineaDto(
                    l.Id, l.ProductoId, l.Producto.Sku, l.Producto.Nombre,
                    l.Producto.UnidadMedidaId, unidad.Codigo, unidad.Nombre,
                    config?.Decimales ?? 0,
                    config?.CantidadMinima ?? 1m,
                    config?.Incremento ?? 1m,
                    l.Cantidad);
            })
            .ToList());
}
