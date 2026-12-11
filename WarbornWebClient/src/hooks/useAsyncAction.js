import { useCallback, useEffect, useRef, useState } from "react"

export const useAsyncAction = (action, { onSuccess, onError } = {}) => {
    const [pending, setPending] = useState(false)
    const [error, setError] = useState(null)
    const actionRef = useRef(action)
    const callbacksRef = useRef({ onSuccess, onError })

    useEffect(() => {
        actionRef.current = action
    }, [action])

    useEffect(() => {
        callbacksRef.current = { onSuccess, onError }
    }, [onSuccess, onError])

    const run = useCallback(async (...args) => {
        setPending(true)
        setError(null)

        try {
            const result = await actionRef.current(...args)
            callbacksRef.current.onSuccess?.(result)
            return result
        } catch (actionError) {
            setError(actionError)
            callbacksRef.current.onError?.(actionError)
            return undefined
        } finally {
            setPending(false)
        }
    }, [])

    const reset = useCallback(() => {
        setError(null)
    }, [])

    return { error, pending, reset, run }
}
