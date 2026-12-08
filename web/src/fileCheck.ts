export const MAX_FILE_SIZE = 10 * 1024 * 1024
const ALLOWED_TYPES = ['application/pdf', 'image/png', 'image/jpeg']

// A quick check in the browser so people get feedback right away.
// The server checks the real file content again, so this is only for convenience.
export function checkFile(file: File): string | null {
  if (!ALLOWED_TYPES.includes(file.type)) return 'Only PDF, PNG and JPG files are supported.'
  if (file.size > MAX_FILE_SIZE) return 'The file is larger than 10 MB.'
  return null
}
