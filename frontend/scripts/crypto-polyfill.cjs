// Ensures globalThis.crypto.getRandomValues exists in older Node runtimes.
// Vite may call getRandomValues during startup (before loading user config).
//
// Node 16 may not expose `crypto.webcrypto`, so we fallback to `randomFillSync`.
try {
  const nodeCrypto = require('crypto')
  const getRandomValues =
    (nodeCrypto.webcrypto && nodeCrypto.webcrypto.getRandomValues
      ? nodeCrypto.webcrypto.getRandomValues.bind(nodeCrypto.webcrypto)
      : (typedArray) => {
          if (
            !typedArray ||
            typeof typedArray !== 'object' ||
            typeof typedArray.byteLength !== 'number'
          ) {
            throw new TypeError('Expected an ArrayBufferView')
          }
          return nodeCrypto.randomFillSync(typedArray)
        })

  if (!globalThis.crypto) {
    globalThis.crypto = { getRandomValues }
  } else if (typeof globalThis.crypto.getRandomValues !== 'function') {
    globalThis.crypto.getRandomValues = getRandomValues
  }
} catch {
  // If we cannot polyfill, let Vite fail with its original error.
}

