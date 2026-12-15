import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = dirname(fileURLToPath(import.meta.url))
const body = await readFile(join(root, '../../../fixtures/opencode-index.json'))

createServer((request, response) => {
  if (request.url === '/index.json') {
    response.writeHead(200, { 'content-type': 'application/json' })
    response.end(body)
    return
  }
  response.writeHead(404)
  response.end()
}).listen(5099)
