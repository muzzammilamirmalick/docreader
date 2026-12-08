import { getPreview } from '../previews'
import type { DocumentDetail } from '../types'

// Shows the original file. It comes from this browser session if the user just uploaded it,
// or from the server if they chose to keep it.
export default function DocumentViewer({ document }: { document: DocumentDetail }) {
  const preview = getPreview(document.id)
  const url = preview?.url ?? (document.hasFile ? `/api/documents/${document.id}/file` : null)
  const type = preview?.type ?? document.contentType

  if (!url) {
    return (
      <div className="viewer empty">
        <p>The original file was not kept.</p>
        <p className="muted">Tick "keep file" when uploading if you want to see it here later.</p>
      </div>
    )
  }

  if (type === 'application/pdf') {
    return <iframe className="viewer" src={url} title={document.fileName} />
  }

  return (
    <div className="viewer">
      <img src={url} alt={document.fileName} />
    </div>
  )
}
