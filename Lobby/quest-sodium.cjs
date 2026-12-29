'use strict'
// The portable sodium-universal backend doesn't expose the Ed25519 DH
// binding required by noise-curve-ed. Use libsodium's existing API for it.
const sodium = require('sodium-javascript')
const sumo = require('libsodium-wrappers-sumo')
if (!sumo.crypto_scalarmult_ed25519_BYTES) throw Error('Sodium initialization pending')
sodium.crypto_scalarmult_ed25519_BYTES = sumo.crypto_scalarmult_ed25519_BYTES
sodium.crypto_scalarmult_ed25519_noclamp = (out, scalar, point) => {
  out.set(sumo.crypto_scalarmult_ed25519_noclamp(scalar, point))
}
module.exports = sodium
