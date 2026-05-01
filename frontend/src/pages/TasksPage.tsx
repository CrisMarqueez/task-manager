import { useEffect, useMemo, useState } from 'react'
import { useApi } from '../lib/api'
import type { TaskDto, TaskItemStatus, UpsertTaskRequest } from '../lib/api'
import { DatePicker } from '../components/DatePicker'

const statusOptions: TaskItemStatus[] = ['Todo', 'InProgress', 'Done']

function toInputDate(dueDate: string | null) {
  if (!dueDate) return ''
  return dueDate
}

function inferTag(task: TaskDto): { label: string; color: string } {
  const text = `${task.title} ${task.description}`.toLowerCase()
  if (text.includes('css') || text.includes('ui') || text.includes('design')) {
    return { label: 'Design system', color: '#ef4444' }
  }
  if (text.includes('dev') || text.includes('bug') || text.includes('api')) {
    return { label: 'Development', color: '#f59e0b' }
  }
  return { label: 'Typography', color: '#3b82f6' }
}

function avatarInitials(task: TaskDto): string[] {
  const words = task.title.trim().split(/\s+/).filter(Boolean)
  const a = words[0]?.slice(0, 1) ?? 'T'
  const b = words[1]?.slice(0, 1) ?? (words[0]?.slice(1, 2) ?? 'M')
  return [a.toUpperCase(), b.toUpperCase()]
}

export function TasksPage() {
  const api = useApi()
  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const [showComposer, setShowComposer] = useState(false)

  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [status, setStatus] = useState<TaskItemStatus>('Todo')
  const [dueDate, setDueDate] = useState<string>('') // yyyy-mm-dd

  const [quickAddStatus, setQuickAddStatus] = useState<TaskItemStatus | null>(null)
  const [quickTitle, setQuickTitle] = useState('')
  const [quickBusy, setQuickBusy] = useState(false)

  const [draggingId, setDraggingId] = useState<string | null>(null)
  const [pickedId, setPickedId] = useState<string | null>(null)
  const [deleteTarget, setDeleteTarget] = useState<TaskDto | null>(null)
  const [deleteBusy, setDeleteBusy] = useState(false)

  const refresh = async () => {
    setError(null)
    setLoading(true)
    try {
      const data = await api.listTasks()
      setTasks(data)
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void refresh()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setPickedId(null)
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  const onCreate = async (e: React.FormEvent) => {
    e.preventDefault()
    setError(null)
    try {
      const payload: UpsertTaskRequest = {
        title,
        description,
        status,
        dueDate: dueDate ? dueDate : null,
      }
      await api.createTask(payload)
      setTitle('')
      setDescription('')
      setStatus('Todo')
      setDueDate('')
      setShowComposer(false)
      await refresh()
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    }
  }

  const onQuickAdd = async (s: TaskItemStatus) => {
    const t = quickTitle.trim()
    if (!t) return

    setQuickBusy(true)
    setError(null)
    try {
      await api.createTask({
        title: t,
        description: '',
        status: s,
        dueDate: null,
      })
      setQuickTitle('')
      setQuickAddStatus(null)
      await refresh()
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    } finally {
      setQuickBusy(false)
    }
  }

  const tasksById = useMemo(() => {
    return new Map(tasks.map((t) => [t.id, t]))
  }, [tasks])

  const moveTaskToStatus = async (taskId: string, nextStatus: TaskItemStatus) => {
    const task = tasksById.get(taskId)
    if (!task) return
    if (task.status === nextStatus) return

    setError(null)
    try {
      // Optimistic UI update
      setTasks((prev) =>
        prev.map((t) => (t.id === taskId ? { ...t, status: nextStatus } : t)),
      )

      await api.updateTask(taskId, {
        title: task.title,
        description: task.description,
        status: nextStatus,
        dueDate: task.dueDate,
      })
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
      await refresh()
    }
  }

  const grouped = useMemo(() => {
    const byStatus: Record<TaskItemStatus, TaskDto[]> = {
      Todo: [],
      InProgress: [],
      Done: [],
    }
    for (const t of tasks) byStatus[t.status].push(t)
    return byStatus
  }, [tasks])

  const confirmDelete = async () => {
    if (!deleteTarget) return
    setDeleteBusy(true)
    setError(null)
    try {
      await api.deleteTask(deleteTarget.id)
      setDeleteTarget(null)
      await refresh()
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err))
    } finally {
      setDeleteBusy(false)
    }
  }

  return (
    <div>
      <div style={{ marginTop: 10, display: 'grid', gap: 12 }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12, alignItems: 'center' }}>
          <div style={{ display: 'flex', gap: 10, alignItems: 'center', flexWrap: 'wrap' }}>
            <button
              className="button buttonPrimary"
              type="button"
              onClick={() => setShowComposer((v) => !v)}
            >
              {showComposer ? 'Close' : 'New task'}
            </button>
            <button className="button" type="button" onClick={refresh} disabled={loading}>
              {loading ? 'Loading…' : 'Refresh'}
            </button>
          </div>
        </div>

        {showComposer ? (
          <div className="formCard">
            <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12, alignItems: 'center' }}>
              <h2>New task</h2>
              <button className="button" type="button" onClick={() => setShowComposer(false)}>
                ✕
              </button>
            </div>

            <form onSubmit={onCreate} style={{ marginTop: 12 }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 220px 180px', gap: 10 }}>
                <div className="field" style={{ marginBottom: 0 }}>
                  <div className="fieldLabel">Title</div>
                  <input
                    className="input"
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                    placeholder="e.g. Review PR"
                    autoFocus
                  />
                </div>
                <div className="field" style={{ marginBottom: 0 }}>
                  <div className="fieldLabel">Status</div>
                  <select
                    className="select"
                    value={status}
                    onChange={(e) => setStatus(e.target.value as TaskItemStatus)}
                  >
                    {statusOptions.map((s) => (
                      <option key={s} value={s}>
                        {s}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="field" style={{ marginBottom: 0 }}>
                  <div className="fieldLabel">Due date</div>
                  <DatePicker value={dueDate} onChange={setDueDate} placeholder="YYYY-MM-DD" />
                </div>
              </div>

              <div className="field" style={{ marginTop: 10 }}>
                <div className="fieldLabel">Description</div>
                <textarea
                  className="textarea"
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  rows={2}
                  placeholder="Optional"
                />
              </div>

              {error ? <div className="errorBox">{error}</div> : null}

              <div style={{ display: 'flex', gap: 10, marginTop: 10 }}>
                <button className="button buttonPrimary" type="submit">
                  Create
                </button>
                <button className="button" type="button" onClick={() => setShowComposer(false)}>
                  Cancel
                </button>
              </div>
            </form>
          </div>
        ) : null}
      </div>

      <div className="board">
        {statusOptions.map((s) => (
          <div
            className={`column${pickedId ? ' columnDropHint' : ''}`}
            key={s}
            onDragOver={(e) => {
              e.preventDefault()
            }}
            onDrop={(e) => {
              e.preventDefault()
              const taskId = e.dataTransfer.getData('text/task-id')
              if (taskId) void moveTaskToStatus(taskId, s)
              setDraggingId(null)
              setPickedId(null)
            }}
            onClick={() => {
              if (!pickedId) return
              void moveTaskToStatus(pickedId, s)
              setPickedId(null)
            }}
          >
            <div className="columnHeader">
              <div className="columnTitle">{s === 'Done' ? 'Completed' : s}</div>
              <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                <button
                  className="iconButton"
                  type="button"
                  title="Add"
                  onClick={() => {
                    setQuickAddStatus((prev) => (prev === s ? null : s))
                    setQuickTitle('')
                  }}
                >
                  +
                </button>
                <button className="iconButton" type="button" title="Menu">
                  …
                </button>
              </div>
            </div>

            <div className="cards">
              {quickAddStatus === s ? (
                <div className="card">
                  <div className="field" style={{ marginBottom: 0 }}>
                    <div className="fieldLabel">Title</div>
                    <input
                      className="input"
                      value={quickTitle}
                      onChange={(e) => setQuickTitle(e.target.value)}
                      placeholder="e.g. Fix bug"
                      autoFocus
                      onKeyDown={(e) => {
                        if (e.key === 'Enter') {
                          e.preventDefault()
                          void onQuickAdd(s)
                        }
                        if (e.key === 'Escape') {
                          setQuickAddStatus(null)
                          setQuickTitle('')
                        }
                      }}
                    />
                  </div>

                  <div className="cardActions" style={{ marginTop: 10 }}>
                    <button
                      className="button buttonPrimary"
                      type="button"
                      onClick={() => void onQuickAdd(s)}
                      disabled={quickBusy}
                    >
                      {quickBusy ? 'Creating…' : 'Create'}
                    </button>
                    <button
                      className="button"
                      type="button"
                      onClick={() => {
                        setQuickAddStatus(null)
                        setQuickTitle('')
                      }}
                      disabled={quickBusy}
                    >
                      Cancel
                    </button>
                  </div>
                </div>
              ) : null}
              {grouped[s].map((t) => (
                <TaskCard
                  key={t.id}
                  task={t}
                  onChange={refresh}
                  dragging={draggingId === t.id}
                  picked={pickedId === t.id}
                  onDragStart={() => setDraggingId(t.id)}
                  onDragEnd={() => setDraggingId(null)}
                  onPickToggle={() => setPickedId((prev) => (prev === t.id ? null : t.id))}
                  onRequestDelete={() => setDeleteTarget(t)}
                />
              ))}
              {grouped[s].length === 0 ? (
                <div style={{ color: 'var(--muted)', fontSize: 13, padding: 8 }}>
                  No items
                </div>
              ) : null}
            </div>
          </div>
        ))}
      </div>

      {deleteTarget ? (
        <div
          className="modalOverlay"
          role="dialog"
          aria-modal="true"
          aria-label="Confirm delete task"
          onMouseDown={(e) => {
            if (e.target === e.currentTarget) setDeleteTarget(null)
          }}
        >
          <div className="modalCard">
            <div className="modalHeader">
              <div>
                <div className="modalTitle">Delete task?</div>
                <div style={{ color: 'var(--muted)', fontSize: 12, marginTop: 4 }}>
                  This action cannot be undone.
                </div>
              </div>
              <button className="boardIconBtn" type="button" onClick={() => setDeleteTarget(null)} title="Close">
                ✕
              </button>
            </div>

            <div className="modalBody">
              You are about to delete:
              {'\n'}
              <span style={{ color: 'var(--text-h)', fontWeight: 650 }}>{deleteTarget.title}</span>
            </div>

            <div className="modalActions">
              <button className="button" type="button" onClick={() => setDeleteTarget(null)} disabled={deleteBusy}>
                Cancel
              </button>
              <button className="button buttonDanger" type="button" onClick={() => void confirmDelete()} disabled={deleteBusy}>
                {deleteBusy ? 'Deleting…' : 'Delete'}
              </button>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  )
}

function TaskCard({
  task,
  onChange,
  dragging,
  picked,
  onDragStart,
  onDragEnd,
  onPickToggle,
  onRequestDelete,
}: {
  task: TaskDto
  onChange: () => Promise<void>
  dragging: boolean
  picked: boolean
  onDragStart: () => void
  onDragEnd: () => void
  onPickToggle: () => void
  onRequestDelete: () => void
}) {
  const api = useApi()
  const [editing, setEditing] = useState(false)
  const [title, setTitle] = useState(task.title)
  const [description, setDescription] = useState(task.description)
  const [status, setStatus] = useState<TaskItemStatus>(task.status)
  const [dueDate, setDueDate] = useState(toInputDate(task.dueDate))
  const [busy, setBusy] = useState(false)

  const onSave = async () => {
    setBusy(true)
    try {
      await api.updateTask(task.id, {
        title,
        description,
        status,
        dueDate: dueDate ? dueDate : null,
      })
      setEditing(false)
      await onChange()
    } finally {
      setBusy(false)
    }
  }

  const onDelete = () => onRequestDelete()

  return (
    <div
      className={`card${picked ? ' cardFloating' : ''}`}
      draggable={!editing}
      onDragStart={(e) => {
        e.dataTransfer.setData('text/task-id', task.id)
        e.dataTransfer.effectAllowed = 'move'
        onDragStart()
      }}
      onDragEnd={() => onDragEnd()}
      style={dragging ? { opacity: 0.55 } : undefined}
      title={editing ? undefined : 'Drag to move'}
      onClick={(e) => {
        // Don't trigger when clicking inner controls
        if ((e.target as HTMLElement).closest('button, a, input, textarea, select')) return
        if (editing) return
        onPickToggle()
      }}
    >
      {!editing ? (
        <>
          <div className="cardMetaRow">
            <div className="cardTag">
              <span
                className="tagDot"
                style={{ background: inferTag(task).color }}
                aria-hidden="true"
              />
              {inferTag(task).label}
            </div>
            <button className="cardMenu" type="button" title="Menu">
              …
            </button>
          </div>

          <div className="cardTitle">{task.title}</div>
          {task.description ? <div className="cardBody">{task.description}</div> : null}

          <div className="avatarRow" aria-label="Assignees">
            {(() => {
              const [a, b] = avatarInitials(task)
              return (
                <>
                  <div className="avatar avatarA">{a}</div>
                  <div className="avatar avatarB">{b}</div>
                </>
              )
            })()}
          </div>

          <div className="cardActions">
            <button className="button" type="button" onClick={() => setEditing(true)} disabled={busy}>
              Edit
            </button>
            <button className="button buttonDanger" type="button" onClick={onDelete} disabled={busy}>
              Remove
            </button>
          </div>
        </>
      ) : (
        <div style={{ display: 'grid', gap: 10 }}>
          <div className="field" style={{ marginBottom: 0 }}>
            <div className="fieldLabel">Title</div>
            <input className="input" value={title} onChange={(e) => setTitle(e.target.value)} />
          </div>
          <div className="field" style={{ marginBottom: 0 }}>
            <div className="fieldLabel">Description</div>
            <textarea
              className="textarea"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              rows={2}
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
            <div className="field" style={{ marginBottom: 0 }}>
              <div className="fieldLabel">Status</div>
              <select
                className="select"
                value={status}
                onChange={(e) => setStatus(e.target.value as TaskItemStatus)}
              >
              {statusOptions.map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <div className="fieldLabel">Due date</div>
              <DatePicker value={dueDate} onChange={setDueDate} placeholder="YYYY-MM-DD" />
            </div>
          </div>
          <div className="cardActions">
            <button className="button buttonPrimary" type="button" onClick={onSave} disabled={busy}>
              Save
            </button>
            <button className="button" type="button" onClick={() => setEditing(false)} disabled={busy}>
              Cancel
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

