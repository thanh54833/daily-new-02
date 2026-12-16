import { usePing } from './features/health/usePing'

export default function App() {
  const { data, isPending, error } = usePing()

  return (
    <>
      <header className="strip">
        <div className="strip-in">
          <a className="mark" href="/">Web</a>
          <nav aria-label="Primary">
            <a href="#status">Status</a>
          </nav>
        </div>
      </header>
      <main className="sheet">
        <div className="hero">
          <div className="board-wrap">
            <div className="board-foot">
              <span className="probe" id="status" role="status">
                {isPending && 'Probing API…'}
                {error && <span role="alert">API unreachable</span>}
                {data && <span>API status: {data.status}</span>}
              </span>
            </div>
          </div>
          <div className="tblock">
            <div className="tb-row">
              <div className="tb-cell">Sheet<b>01 / 01</b></div>
              <div className="tb-cell">Rev<b>A</b></div>
              <div className="tb-cell">Net<b>/api/ping</b></div>
            </div>
            <div className="tb-main">
              <h1>Web <em>{data ? 'online' : error ? 'offline' : 'probing'}</em></h1>
              <p className="lede">Frontend wired to the API health net.</p>
            </div>
          </div>
        </div>
      </main>
    </>
  )
}
