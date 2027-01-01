// Adapted for Vindur Marine. See the repository NOTICE for original copyright and attribution.
// SPDX-License-Identifier: Apache-2.0

namespace VindurMarine.Nmea2000.Runtime;

public sealed class PgnDecodeException(string message) : Exception(message);

public sealed class PgnEncodeException(string message) : Exception(message);
