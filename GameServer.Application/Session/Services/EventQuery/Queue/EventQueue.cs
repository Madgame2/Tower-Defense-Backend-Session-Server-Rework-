using GameServer.Domain.Services.EventQueue.interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.EventQuery.Queue
{

    public class EventQueue<T> : IEventQueue<T> where T : struct
    {
        private T[] _buffer;

        private int _head;
        private int _tail;
        private int _count;

        public int Count => _count;

        public EventQueue(int capacity = 64)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            _buffer = new T[capacity];
        }

        public void Enqueue(in T eventData)
        {
            EnsureCapacity();

            _buffer[_tail] = eventData;

            _tail = (_tail + 1) % _buffer.Length;

            _count++;
        }

        public int Drain(Span<T> destination)
        {
            int count = Math.Min(_count, destination.Length);

            if (count == 0)
                return 0;

            int firstPart = Math.Min(count, _buffer.Length - _head);

            // Копируем первую непрерывную часть.
            _buffer.AsSpan(_head, firstPart)
                .CopyTo(destination);

            int secondPart = count - firstPart;

            // Если буфер обернулся, копируем остаток.
            if (secondPart > 0)
            {
                _buffer.AsSpan(0, secondPart)
                    .CopyTo(destination.Slice(firstPart));
            }

            _head = (_head + count) % _buffer.Length;

            _count -= count;

            return count;
        }

        private void EnsureCapacity()
        {
            if (_count < _buffer.Length)
                return;

            int newCapacity = _buffer.Length * 2;

            T[] newBuffer = new T[newCapacity];

            int firstPart = Math.Min(_count, _buffer.Length - _head);

            _buffer.AsSpan(_head, firstPart)
                .CopyTo(newBuffer);

            int secondPart = _count - firstPart;

            if (secondPart > 0)
            {
                _buffer.AsSpan(0, secondPart)
                    .CopyTo(newBuffer.AsSpan(firstPart));
            }

            _buffer = newBuffer;

            _head = 0;
            _tail = _count;
        }
    }

}
