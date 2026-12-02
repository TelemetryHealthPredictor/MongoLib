using MongoDB.Driver;
using MongoLib.Documents;
using ParameterDataLib;
using ParameterDataLib.Enums;

namespace MongoLib
{
    internal sealed class TelemetryWriter : ITelemetryWriter
    {
        private readonly MongoContext _context;

        internal TelemetryWriter(MongoContext context)
        {
            _context = context;
        }

        public async Task<bool> TryCreateFlightAsync(long flightId, FlightSource source, FlightValidity validity, DateTime startTime, CancellationToken ct = default)
        {
            DateTime startUtc = DateTime.SpecifyKind(startTime, DateTimeKind.Utc);

            FlightDocument flight = new FlightDocument
            {
                FlightId = flightId,
                StartTime = startUtc,
                EndTime = startUtc,
                Validity = validity,
                Source = source,
                UsedForBaseline = false
            };

            try
            {
                await _context.Flights.InsertOneAsync(flight, cancellationToken: ct);
                return true;
            }
            catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                // The unique index on flightId: this flight is already stored
                return false;
            }
        }

        public async Task WritePacketsAsync(long flightId, IEnumerable<ParameterData[]> packets, CancellationToken ct = default)
        {
            List<TelemetryPacketDocument> documents = [];
            DateTime latestTimestamp = DateTime.MinValue;

            foreach (ParameterData[] packet in packets)
            {
                if (packet is null || packet.Length == 0)
                {
                    continue;
                }

                ulong timestampMs = packet[0].TimestampMS;
                DateTime timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)timestampMs).UtcDateTime;

                if (timestamp > latestTimestamp)
                {
                    latestTimestamp = timestamp;
                }

                string[] fields = new string[packet.Length];
                double[] values = new double[packet.Length];

                for (int i = 0; i < packet.Length; i++)
                {
                    fields[i] = packet[i].Name;
                    values[i] = packet[i].Value;
                }

                documents.Add(new TelemetryPacketDocument
                {
                    FlightId = flightId,
                    Timestamp = timestamp,
                    Fields = fields,
                    Values = values
                });
            }

            if (documents.Count == 0)
            {
                return;
            }

            await _context.TelemetryPackets.InsertManyAsync(documents, cancellationToken: ct);

            // Move the flight's EndTime forward to the timestamp of the newest packet written
            await _context.Flights.UpdateOneAsync(
                Builders<FlightDocument>.Filter.Eq(x => x.FlightId, flightId),
                Builders<FlightDocument>.Update.Max(x => x.EndTime, latestTimestamp),
                cancellationToken: ct);
        }
    }
}
