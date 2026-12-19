// OpenCode lists only commands under "/". This gives every installed skill a command with the same name.

const rows = (result) => (Array.isArray(result) ? result : (result?.data ?? []))

export default {
  id: "skill-commands",
  async setup(ctx) {
    let skills = []

    const load = async () => {
      const ours = new Set(skills.map((skill) => skill.id))
      // A command the user or OpenCode already has keeps its name.
      const taken = new Set(rows(await ctx.command.list()).map((command) => command.name).filter((name) => !ours.has(name)))
      // Skills that are part of OpenCode have a skill:// path and are left out.
      skills = rows(await ctx.skill.list()).filter((skill) => !String(skill.path ?? "").startsWith("skill://") && !taken.has(skill.id))
    }

    await load()
    await ctx.command.transform((editor) => {
      for (const skill of skills) {
        editor.add({
          name: skill.id,
          description: String(skill.description ?? "Skill").replace(/\s+/g, " ").trim(),
          execute: async ({ sessionID, prompt, delivery }) => {
            const request = (prompt.text ?? "").trim()
            await ctx.session.prompt({
              ...prompt,
              sessionID,
              delivery,
              text: request ? `Use the ${skill.id} skill for this:\n\n${request}` : `Use the ${skill.id} skill.`,
              skills: [...(prompt.skills ?? []).filter((item) => item.id !== skill.id), { id: skill.id }],
            })
          },
        })
      }
    })

    const key = () => JSON.stringify(skills.map((skill) => [skill.id, skill.description]))
    let queue = Promise.resolve()
    const refresh = () =>
      (queue = queue.then(async () => {
        const before = key()
        await load()
        if (key() !== before) await ctx.command.reload()
      }).catch((error) => console.error("skill-commands could not refresh", error)))

    // OpenCode starts plugins before it has read the skill folders, so look again shortly after.
    const timers = [300, 1000, 3000, 8000].map((delay) => setTimeout(refresh, delay))

    // Keep up with skills that are added, changed or removed while OpenCode is open.
    const stop = new AbortController()
    void (async () => {
      try {
        for await (const _ of ctx.event.subscribe({ types: ["skill.updated", "command.updated"], signal: stop.signal })) void refresh()
      } catch (error) {
        if (!stop.signal.aborted) console.error("skill-commands stopped following skill changes", error)
      }
    })()
    return () => {
      timers.forEach(clearTimeout)
      stop.abort()
    }
  },
}
