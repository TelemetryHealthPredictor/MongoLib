using MongoDB.Bson;
using MongoDB.Driver;
using MongoLib.Documents;
using ParameterDataLib;

namespace MongoLib
{
    internal sealed class TelemetryWriter : ITelemetryWriter
    {
        private readonly MongoContext _context;

        internal TelemetryWriter(MongoContext context)
        {
            _context = context;
        }

        public async Task<FlightDocument> CreateFlightAsync(DateTime startTime, CancellationToken ct = default)
        {
            FlightDocument flight = new FlightDocument
            {
                StartTime = startTime,
                Status = FlightStatus.Open,
            };

            await _context.Flights.InsertOneAsync(flight, cancellationToken: ct);
            return flight;
        }

        public async Task CloseFlightAsync(string flightId, CancellationToken ct = default)
        {
            TelemetryPacketDocument? latestPacket = await _context.TelemetryPackets
                .Find(x => x.FlightId == flightId)
                .SortByDescending(x => x.TimestampMS)
                .FirstOrDefaultAsync(ct);

            DateTime? endTime = latestPacket is not null
                ? DateTimeOffset.FromUnixTimeMilliseconds((long)latestPacket.TimestampMS).UtcDateTime
                : null;

            UpdateResult result = await _context.Flights.UpdateOneAsync(
                Builders<FlightDocument>.Filter.Eq(x => x.Id, flightId),
                Builders<FlightDocument>.Update
                    .Set(x => x.EndTime, endTime)
                    .Set(x => x.Status, FlightStatus.Closed),
                cancellationToken: ct);

            if (result.MatchedCount == 0)
            {
                throw new InvalidOperationException($"Flight '{flightId}' does not exist.");
            }
        }

        public async Task WritePacketAsync(ParameterData[] measurements, CancellationToken ct = default)
        {
            if (measurements is null || measurements.Length == 0)
            {
                return;
            }

            // Find the currently open flight
            FlightDocument? openFlight = await _context.Flights
                .Find(x => x.Status == FlightStatus.Open)
                .FirstOrDefaultAsync(ct);

            if (openFlight is null)
            {
                throw new InvalidOperationException("No flight is currently open.");
            }

            // Extract names and values keeping them in the same order
            string[] fields = new string[measurements.Length];
            double[] values = new double[measurements.Length];

            for (int i = 0; i < measurements.Length; i++)
            {
                fields[i] = measurements[i].Name;
                values[i] = measurements[i].Value;
            }

            TelemetryPacketDocument packet = new TelemetryPacketDocument
            {
                FlightId = openFlight.Id,
                TimestampMS = measurements[0].TimestampMS,
                Fields = fields,
                Values = values
            };

            await _context.TelemetryPackets.InsertOneAsync(packet, cancellationToken: ct);
        }
    }
}