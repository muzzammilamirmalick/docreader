import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api } from '../api'
import DropZone from '../components/DropZone'
import { checkFile } from '../fileCheck'
import { rememberPreview } from '../previews'

export default function UploadPage() {
  const navigate = useNavigate()
  const [keepFile, setKeepFile] = useState(false)
  const [busyWith, setBusyWith] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [samples, setSamples] = useState<{ fileName: string; description: string }[]>([])

  // Sample files let visitors try an upload without a document of their own.
  // If the demo is turned off on the server, the list is simply empty.
  useEffect(() => {
    api.listSamples().then(setSamples).catch(() => setSamples([]))
  }, [])

  async function uploadSample(fileName: string) {
    try {
      handleFile(await api.fetchSample(fileName))
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not load the sample.')
    }
  }

  async function handleFile(file: File) {
    const problem = checkFile(file)
    if (problem) {
      setError(problem)
      return
    }

    setError(null)
    setBusyWith(file.name)
    try {
      const document = await api.uploadDocument(file, keepFile)
      rememberPreview(document.id, file)
      navigate(`/documents/${document.id}`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Upload failed.')
    } finally {
      setBusyWith(null)
    }
  }

  return (
    <div className="page narrow">
      <h1>Read a document</h1>
      <p className="muted">
        Upload an invoice, receipt or bank statement. DocReader pulls out the numbers and checks that
        they add up.
      </p>

      <DropZone onFile={handleFile} disabled={busyWith !== null} />

      <label className="checkbox">
        <input type="checkbox" checked={keepFile} onChange={(e) => setKeepFile(e.target.checked)} />
        Keep the original file after processing
      </label>
      <p className="hint">
        If this is not ticked, the file is deleted as soon as it has been read. Only the extracted
        fields are saved.
      </p>

      {samples.length > 0 && (
        <div className="samples">
          <p className="samples-title">No document handy? Try a sample:</p>
          <div className="sample-buttons">
            {samples.map((sample) => (
              <button
                key={sample.fileName}
                type="button"
                className="button-secondary small"
                title={sample.description}
                disabled={busyWith !== null}
                onClick={() => uploadSample(sample.fileName)}
              >
                {sample.fileName}
              </button>
            ))}
          </div>
          <p className="hint">Samples use made-up companies. Their results are saved, so they work instantly.</p>
        </div>
      )}

      {busyWith && (
        <p className="status" role="status">
          Reading {busyWith}. This usually takes a few seconds...
        </p>
      )}
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
    </div>
  )
}
