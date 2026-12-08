// Keeps a browser-only link to files uploaded in this session, so the review screen
// can show the original even when the server did not keep a copy.
const previews = new Map<number, { url: string; type: string }>()

export function rememberPreview(documentId: number, file: File) {
  previews.set(documentId, { url: URL.createObjectURL(file), type: file.type })
}

export function getPreview(documentId: number) {
  return previews.get(documentId)
}
